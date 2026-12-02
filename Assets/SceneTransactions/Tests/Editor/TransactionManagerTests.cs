using System;
using NUnit.Framework;

namespace RadTadDev.SceneTransactions.Tests
{
    /// <summary>
    /// Edit mode tests for creating transactions. Nothing here loads a scene.
    /// </summary>
    public class TransactionManagerTests : TestBase
    {
        private TransactionManager _manager;
        private DoNothingDriver _driver;

        [SetUp]
        public void SetUp()
        {
            _manager = new TransactionManager(DoNothing, DoNothing);
            _driver = new DoNothingDriver();
        }

        // ---- MakeLoad ----

        [Test]
        public void MakeLoad_NullScenes_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _manager.MakeLoad(null, _driver));
        }

        [Test]
        public void MakeLoad_NullDriver_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _manager.MakeLoad(List(Scenes.A), null));
        }

        [Test]
        public void MakeLoad_NullInstaller_ThrowsArgumentNullException()
        {
            var manager = new TransactionManager(null, DoNothing);

            Assert.Throws<ArgumentNullException>(() => manager.MakeLoad(List(Scenes.A), _driver));
        }

        [Test]
        public void MakeLoad_EmptyList_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _manager.MakeLoad(List(), _driver));
        }

        [Test]
        public void MakeLoad_NullEntry_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _manager.MakeLoad(List(Scenes.A, null), _driver));
        }

        [Test]
        public void MakeLoad_SameSceneTwice_ThrowsArgumentException()
        {
            // A different SceneReference object with the same name still counts as the same scene.
            var copy = new SceneReference("A");

            Assert.Throws<ArgumentException>(() => _manager.MakeLoad(List(Scenes.A, copy), _driver));
        }

        [Test]
        public void MakeLoad_DoesNotStartLoading()
        {
            var load = _manager.MakeLoad(List(Scenes.A, Scenes.B), _driver);

            Assert.AreEqual(0, _driver.Calls);
            Assert.IsFalse(load.IsFinished);
            Assert.IsFalse(load.IsFaulted);
        }

        // ---- MakeUnload ----

        [Test]
        public void MakeUnload_NullScenes_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _manager.MakeUnload(null, _driver));
        }

        [Test]
        public void MakeUnload_NullDriver_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _manager.MakeUnload(List(Scenes.A), null));
        }

        [Test]
        public void MakeUnload_NullUninstaller_ThrowsArgumentNullException()
        {
            var manager = new TransactionManager(DoNothing, null);

            Assert.Throws<ArgumentNullException>(() => manager.MakeUnload(List(Scenes.A), _driver));
        }

        [Test]
        public void MakeUnload_EmptyList_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _manager.MakeUnload(List(), _driver));
        }

        [Test]
        public void MakeUnload_NullEntry_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _manager.MakeUnload(List(Scenes.A, null), _driver));
        }

        [Test]
        public void MakeUnload_SameSceneTwice_ThrowsArgumentException()
        {
            var copy = new SceneReference("A");

            Assert.Throws<ArgumentException>(() => _manager.MakeUnload(List(Scenes.A, copy), _driver));
        }

        [Test]
        public void MakeUnload_DoesNotStartUnloading()
        {
            var unload = _manager.MakeUnload(List(Scenes.A, Scenes.B), _driver);

            Assert.AreEqual(0, _driver.Calls);
            Assert.IsFalse(unload.IsFinished);
            Assert.IsFalse(unload.IsFaulted);
        }
    }
}
