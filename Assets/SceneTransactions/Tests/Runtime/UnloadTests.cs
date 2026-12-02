using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace RadTadDev.SceneTransactions.Tests
{
    /// <summary>
    /// Play mode tests for unload transactions. Scenes are loaded straight through Unity first,
    /// so these tests don't depend on load transactions working.
    /// </summary>
    public class UnloadTests : TestBase
    {
        private readonly DefaultDriver _driver = new();

        // ---- Unloading ----

        [Test]
        public async Task OneScene_IsUnloaded()
        {
            await LoadDirectly(Scenes.A);
            var manager = new TransactionManager(DoNothing, DoNothing);
            var unload = manager.MakeUnload(List(Scenes.A), _driver);

            await unload.RunAsync(CancellationToken.None);

            Assert.IsFalse(IsLoaded(Scenes.A));
            Assert.IsTrue(unload.IsFinished);
            Assert.IsFalse(unload.IsFaulted);
        }

        [Test]
        public async Task SeveralScenes_AreAllUnloaded()
        {
            await LoadDirectly(Scenes.A, Scenes.B, Scenes.C);
            var manager = new TransactionManager(DoNothing, DoNothing);

            await manager.MakeUnload(List(Scenes.A, Scenes.B, Scenes.C), _driver).RunAsync(CancellationToken.None);

            Assert.IsFalse(IsLoaded(Scenes.A));
            Assert.IsFalse(IsLoaded(Scenes.B));
            Assert.IsFalse(IsLoaded(Scenes.C));
        }

        [Test]
        public async Task LoadThenUnload_WithTransactions()
        {
            var manager = new TransactionManager(DoNothing, DoNothing);

            await manager.MakeLoad(List(Scenes.A, Scenes.B), _driver).RunAsync(CancellationToken.None);
            await manager.MakeUnload(List(Scenes.A, Scenes.B), _driver).RunAsync(CancellationToken.None);

            Assert.IsFalse(IsLoaded(Scenes.A));
            Assert.IsFalse(IsLoaded(Scenes.B));
        }

        // ---- Uninstallers ----

        [Test]
        public async Task Uninstallers_RunInListOrder()
        {
            await LoadDirectly(Scenes.A, Scenes.B, Scenes.C);
            var uninstalled = new List<string>();
            var manager = new TransactionManager(DoNothing, (scene, token) =>
            {
                uninstalled.Add(scene.name);
                return Task.CompletedTask;
            });

            await manager.MakeUnload(List(Scenes.C, Scenes.A, Scenes.B), _driver).RunAsync(CancellationToken.None);

            CollectionAssert.AreEqual(new[] { "C", "A", "B" }, uninstalled);
        }

        [Test]
        public async Task Uninstallers_RunBeforeAnySceneUnloads()
        {
            await LoadDirectly(Scenes.A, Scenes.B, Scenes.C);
            var everythingLoaded = new List<bool>();
            var manager = new TransactionManager(DoNothing, (scene, token) =>
            {
                everythingLoaded.Add(IsLoaded(Scenes.A) && IsLoaded(Scenes.B) && IsLoaded(Scenes.C));
                return Task.CompletedTask;
            });

            await manager.MakeUnload(List(Scenes.A, Scenes.B, Scenes.C), _driver).RunAsync(CancellationToken.None);

            CollectionAssert.AreEqual(new[] { true, true, true }, everythingLoaded);
        }

        [Test]
        public async Task Uninstallers_RunOneAtATime()
        {
            await LoadDirectly(Scenes.A, Scenes.B);
            var events = new List<string>();
            var manager = new TransactionManager(DoNothing, async (scene, token) =>
            {
                events.Add($"start {scene.name}");
                await Task.Yield();
                events.Add($"end {scene.name}");
            });

            await manager.MakeUnload(List(Scenes.A, Scenes.B), _driver).RunAsync(CancellationToken.None);

            CollectionAssert.AreEqual(new[] { "start A", "end A", "start B", "end B" }, events);
        }

        [Test]
        public async Task Uninstaller_GetsTheScene()
        {
            await LoadDirectly(Scenes.A);
            string name = null;
            var wasLoaded = false;
            var manager = new TransactionManager(DoNothing, (scene, token) =>
            {
                name = scene.name;
                wasLoaded = scene.isLoaded;
                return Task.CompletedTask;
            });

            await manager.MakeUnload(List(Scenes.A), _driver).RunAsync(CancellationToken.None);

            Assert.AreEqual("A", name);
            Assert.IsTrue(wasLoaded);
        }

        [Test]
        public async Task UninstallerThrows_FailsAndNothingUnloads()
        {
            await LoadDirectly(Scenes.A, Scenes.B);
            var uninstallerError = new InvalidOperationException("uninstaller broke");
            var uninstalled = new List<string>();
            var manager = new TransactionManager(DoNothing, (scene, token) =>
            {
                uninstalled.Add(scene.name);
                throw uninstallerError;
            });
            var unload = manager.MakeUnload(List(Scenes.A, Scenes.B), _driver);

            var error = await RunAndCatch(unload);

            Assert.IsInstanceOf<SceneTransactionException>(error);
            Assert.AreSame(uninstallerError, error.InnerException);
            CollectionAssert.AreEqual(new[] { "A" }, uninstalled);
            Assert.IsTrue(unload.IsFaulted);
            Assert.IsTrue(IsLoaded(Scenes.A));
            Assert.IsTrue(IsLoaded(Scenes.B));
        }

        // ---- Scenes that can't be unloaded ----

        [Test]
        public async Task SceneNotLoaded_FailsBeforeAnyUninstaller()
        {
            await LoadDirectly(Scenes.A);
            var uninstalled = 0;
            var manager = new TransactionManager(DoNothing, (scene, token) =>
            {
                uninstalled++;
                return Task.CompletedTask;
            });

            var error = await RunAndCatch(manager.MakeUnload(List(Scenes.A, Scenes.B), _driver));

            Assert.IsInstanceOf<SceneTransactionException>(error);
            Assert.AreEqual(0, uninstalled);
            Assert.IsTrue(IsLoaded(Scenes.A));
        }

        [Test]
        public async Task SceneStillLoading_Fails()
        {
            var manager = new TransactionManager(DoNothing, DoNothing);
            var load = manager.MakeLoad(List(Scenes.A), _driver);
            var unload = manager.MakeUnload(List(Scenes.A), _driver);

            var loadRun = RunAndCatch(load); // started, not awaited yet
            var unloadError = await RunAndCatch(unload);
            var loadError = await loadRun;

            Assert.IsInstanceOf<SceneTransactionException>(unloadError);
            Assert.IsNull(loadError);
            Assert.IsTrue(IsLoaded(Scenes.A));
        }

        [Test]
        public async Task SameSceneInTwoOverlappingUnloads_SecondFails()
        {
            await LoadDirectly(Scenes.A);
            var uninstalled = 0;
            var manager = new TransactionManager(DoNothing, (scene, token) =>
            {
                uninstalled++;
                return Task.CompletedTask;
            });
            var first = manager.MakeUnload(List(Scenes.A), _driver);
            var second = manager.MakeUnload(List(Scenes.A), _driver);

            var firstRun = RunAndCatch(first); // started, not awaited yet
            var secondError = await RunAndCatch(second);
            var firstError = await firstRun;

            Assert.IsNull(firstError);
            Assert.IsInstanceOf<SceneTransactionException>(secondError);
            Assert.AreEqual(1, uninstalled);
            Assert.IsFalse(IsLoaded(Scenes.A));
        }

        // ---- Driver failures ----

        [Test]
        public async Task DriverFails_FailsAfterUninstalling()
        {
            await LoadDirectly(Scenes.A);
            var uninstalled = 0;
            var manager = new TransactionManager(DoNothing, (scene, token) =>
            {
                uninstalled++;
                return Task.CompletedTask;
            });
            var unload = manager.MakeUnload(List(Scenes.A), new FailingDriver());

            var error = await RunAndCatch(unload);

            Assert.IsInstanceOf<SceneTransactionException>(error);
            StringAssert.EndsWith("scenes: A.", error.Message);
            Assert.AreEqual(1, uninstalled);
            Assert.IsTrue(IsLoaded(Scenes.A));
        }

        [Test]
        public async Task AfterAFailedUnload_TheSameSceneCanUnloadAgain()
        {
            await LoadDirectly(Scenes.A);
            var manager = new TransactionManager(DoNothing, DoNothing);
            await RunAndCatch(manager.MakeUnload(List(Scenes.A), new FailingDriver()));

            var error = await RunAndCatch(manager.MakeUnload(List(Scenes.A), _driver));

            Assert.IsNull(error);
            Assert.IsFalse(IsLoaded(Scenes.A));
        }

        // ---- App closing ----

        [Test]
        public async Task AppClosing_StopsBeforeUninstalling()
        {
            await LoadDirectly(Scenes.A);
            var uninstalled = 0;
            var manager = new TransactionManager(DoNothing, (scene, token) =>
            {
                uninstalled++;
                return Task.CompletedTask;
            });
            var appClosed = new CancellationToken(true);

            var error = await RunAndCatch(manager.MakeUnload(List(Scenes.A), _driver), appClosed);

            Assert.IsInstanceOf<OperationCanceledException>(error);
            Assert.AreEqual(0, uninstalled);
            Assert.IsTrue(IsLoaded(Scenes.A));
        }
    }
}
