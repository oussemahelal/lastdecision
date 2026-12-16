using System.IO;
using System.Text.RegularExpressions;
using LastDecision.Core;
using LastDecision.Narrative;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LastDecision.Tests.EditMode
{
    public sealed class SaveServiceTests
    {
        private string directory;
        private SaveService service;
        private string SavePath => Path.Combine(directory, SaveService.FileName);

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "LastDecisionSaveTests_" + Path.GetRandomFileName());
            Directory.CreateDirectory(directory);
            service = new SaveService(directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }

        [Test]
        public void TryLoad_NoFile_ReturnsFalse()
        {
            Assert.IsFalse(service.TryLoad(out SaveData data));
            Assert.IsNull(data);
        }

        [Test]
        public void SaveThenLoad_RoundTripsAndWritesCurrentVersion()
        {
            var original = new SaveData { player = new PlayerState { day = 3, money = 42 }, currentEventId = "street" };

            Assert.IsTrue(service.Save(original));
            Assert.IsTrue(service.TryLoad(out SaveData loaded));

            Assert.AreEqual(SaveService.CurrentVersion, loaded.version);
            Assert.AreEqual(3, loaded.player.day);
            Assert.AreEqual(42, loaded.player.money);
            Assert.AreEqual("street", loaded.currentEventId);
            Assert.IsFalse(File.Exists(SavePath + ".tmp"));
        }

        [Test]
        public void TryLoad_PrototypeSaveWithoutVersion_IsMigrated()
        {
            const string prototypeJson =
                "{\"player\":{\"day\":2,\"money\":1700,\"reputation\":42,\"influence\":25,\"stress\":27,\"energy\":90},\"currentEventId\":\"client\"}";
            File.WriteAllText(SavePath, prototypeJson);

            Assert.IsTrue(service.TryLoad(out SaveData loaded));

            Assert.AreEqual(1, loaded.version);
            Assert.AreEqual(2, loaded.player.day);
            Assert.AreEqual(1700, loaded.player.money);
            Assert.AreEqual("client", loaded.currentEventId);
        }

        [Test]
        public void TryLoad_CorruptJson_ReturnsFalseAndKeepsBackup()
        {
            File.WriteAllText(SavePath, "{ this is not json");
            LogAssert.Expect(LogType.Error, new Regex("not valid JSON"));

            Assert.IsFalse(service.TryLoad(out _));

            Assert.IsFalse(File.Exists(SavePath));
            Assert.IsTrue(File.Exists(SavePath + ".bak"));
        }

        [Test]
        public void TryLoad_NewerVersion_IsRejected()
        {
            File.WriteAllText(SavePath, "{\"version\":99,\"player\":{\"day\":1},\"currentEventId\":\"morning\"}");
            LogAssert.Expect(LogType.Error, new Regex("newer than supported"));

            Assert.IsFalse(service.TryLoad(out _));
        }

        [Test]
        public void TryLoad_OnlyTempFileExists_RecoversIt()
        {
            service.Save(new SaveData { player = new PlayerState { money = 7 }, currentEventId = "morning" });
            File.Move(SavePath, SavePath + ".tmp");

            Assert.IsTrue(service.TryLoad(out SaveData loaded));
            Assert.AreEqual(7, loaded.player.money);
            Assert.IsTrue(File.Exists(SavePath));
        }

        [Test]
        public void TryLoad_PartialTempFileNextToSave_KeepsSave()
        {
            service.Save(new SaveData { player = new PlayerState { money = 7 }, currentEventId = "morning" });
            File.WriteAllText(SavePath + ".tmp", "{ partial");

            Assert.IsTrue(service.TryLoad(out SaveData loaded));
            Assert.AreEqual(7, loaded.player.money);
            Assert.IsFalse(File.Exists(SavePath + ".tmp"));
        }

        [Test]
        public void Delete_RemovesSave()
        {
            service.Save(new SaveData { player = new PlayerState(), currentEventId = "morning" });

            service.Delete();

            Assert.IsFalse(service.TryLoad(out _));
        }
    }
}
