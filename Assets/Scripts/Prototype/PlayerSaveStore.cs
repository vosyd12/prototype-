using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace MallowSpellpack
{
    public sealed class PlayerSaveStore
    {
        [Serializable]
        private sealed class SaveEnvelope
        {
            public int SchemaVersion = 1;
            public string Payload;
            public string Hash;
        }

        public string Path
        {
            get;
        }
        public string LastError
        {
            get; private set;
        }

        public bool WritesBlocked { get; private set; }

        private bool loadedFromBackup;
        private bool loadChecked;

        public PlayerSaveStore(string directory)
        {
            Path = System.IO.Path.Combine(directory, "player.json");
        }

        public bool TryLoad(Func<PlayerSaveDto, bool> apply, out bool recovered)
        {
            recovered = false;
            loadChecked = true;
            LastError = null;
            WritesBlocked = false;
            loadedFromBackup = false;
            bool foundSave = false;
            foreach (string file in new[] { Path, Path + ".bak" })
            {
                if (!File.Exists(file))
                {
                    continue;
                }

                foundSave = true;

                try
                {
                    SaveEnvelope envelope = JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(file));
                    if (envelope == null || envelope.SchemaVersion != 1 || string.IsNullOrEmpty(envelope.Payload)
                        || envelope.Hash != Hash(envelope.Payload))
                    {
                        throw new InvalidDataException("저장 파일의 형식 또는 손상 검사에 실패했습니다.");
                    }

                    PlayerSaveDto data = JsonUtility.FromJson<PlayerSaveDto>(envelope.Payload);
                    if (data == null || data.SchemaVersion < 1
                        || data.SchemaVersion > PlayerSaveDto.CurrentSchemaVersion || !apply(data))
                    {
                        throw new InvalidDataException("현재 데이터와 저장 내용이 맞지 않습니다.");
                    }

                    recovered = file != Path;
                    loadedFromBackup = recovered;
                    return true;
                }
                catch (Exception exception)
                {
                    LastError = exception.Message;
                    // 실패한 후보는 원래 위치에 남기고 진단용 사본만 보관한다.
                    string preserved = file + ".invalid-" + DateTime.UtcNow.Ticks + "-" + Guid.NewGuid().ToString("N");
                    try
                    {
                        File.Copy(file, preserved);
                    }
                    catch (Exception preservationError)
                    {
                        WritesBlocked = true;
                        LastError += " 원본 보존 실패로 덮어쓰기를 차단했습니다: " + preservationError.Message;
                    }
                }
            }

            // 저장 없음과 복원 실패는 다르다. 실패한 진행을 새 게임 저장으로 대체하지 않는다.
            WritesBlocked |= foundSave;
            if (!foundSave)
            {
                try
                {
                    string directory = System.IO.Path.GetDirectoryName(Path);
                    if (Directory.Exists(directory) && Directory.GetFiles(directory, "player.json*.invalid-*").Length > 0)
                    {
                        WritesBlocked = true;
                        LastError = "보존된 저장 사본만 존재하므로 새 진행 기록을 차단했습니다.";
                    }
                }
                catch (Exception exception)
                {
                    WritesBlocked = true;
                    LastError = "기존 저장 확인 실패로 기록을 차단했습니다: " + exception.Message;
                }
            }
            return false;
        }

        public bool Save(PlayerSaveDto data)
        {
            if (WritesBlocked)
            {
                return false;
            }

            string temporary = Path + ".tmp";
            try
            {
                if (!loadChecked)
                {
                    string directory = System.IO.Path.GetDirectoryName(Path);
                    if (File.Exists(Path) || File.Exists(Path + ".bak")
                        || (Directory.Exists(directory) && Directory.GetFiles(directory, "player.json*.invalid-*").Length > 0))
                    {
                        WritesBlocked = true;
                        LastError = "기존 저장을 먼저 불러오고 검증한 뒤 기록해야 합니다.";
                        return false;
                    }
                    loadChecked = true;
                }
                if (data == null || data.SchemaVersion != PlayerSaveDto.CurrentSchemaVersion)
                {
                    throw new InvalidDataException("새 저장에는 현재 스키마의 스냅샷이 필요합니다.");
                }
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
                data.SavedAtUtcTicks = DateTime.UtcNow.Ticks;
                string payload = JsonUtility.ToJson(data);
                var envelope = new SaveEnvelope { Payload = payload, Hash = Hash(payload) };
                File.WriteAllText(temporary, JsonUtility.ToJson(envelope, true), new UTF8Encoding(false));
                if (File.Exists(Path))
                {
                    // 복구 직후에는 잘못된 주 저장으로 유효한 백업을 덮어쓰지 않는다.
                    File.Replace(temporary, Path, loadedFromBackup ? null : Path + ".bak");
                }
                else
                {
                    File.Move(temporary, Path);
                }

                LastError = null;
                loadedFromBackup = false;
                return true;
            }
            catch (Exception exception)
            {
                LastError = exception.Message;
                return false;
            }
        }

        private static string Hash(string text)
        {
            using (SHA256 algorithm = SHA256.Create())
            {
                return BitConverter.ToString(algorithm.ComputeHash(Encoding.UTF8.GetBytes(text)))
                    .Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
