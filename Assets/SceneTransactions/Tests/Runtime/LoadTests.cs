using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace RadTadDev.SceneTransactions.Tests
{
    /// <summary>
    /// Play mode tests for load transactions. Each test starts with no test scene loaded.
    /// </summary>
    public class LoadTests : TestBase
    {
        private readonly DefaultDriver _driver = new();

        // ---- Loading ----

        [Test]
        public async Task OneScene_IsLoaded()
        {
            var manager = new TransactionManager(DoNothing, DoNothing);
            var load = manager.MakeLoad(List(Scenes.A), _driver);

            await load.RunAsync(CancellationToken.None);

            Assert.IsTrue(IsLoaded(Scenes.A));
            Assert.IsTrue(load.IsFinished);
            Assert.IsFalse(load.IsFaulted);
        }

        [Test]
        public async Task SeveralScenes_AreAllLoaded()
        {
            var manager = new TransactionManager(DoNothing, DoNothing);
            var load = manager.MakeLoad(List(Scenes.A, Scenes.B, Scenes.C), _driver);

            await load.RunAsync(CancellationToken.None);

            Assert.IsTrue(IsLoaded(Scenes.A));
            Assert.IsTrue(IsLoaded(Scenes.B));
            Assert.IsTrue(IsLoaded(Scenes.C));
        }

        // ---- Installers ----

        [Test]
        public async Task Installers_RunInListOrder()
        {
            var installed = new List<string>();
            var manager = new TransactionManager((scene, token) =>
            {
                installed.Add(scene.name);
                return Task.CompletedTask;
            }, DoNothing);

            await manager.MakeLoad(List(Scenes.C, Scenes.A, Scenes.B), _driver).RunAsync(CancellationToken.None);

            CollectionAssert.AreEqual(new[] { "C", "A", "B" }, installed);
        }

        [Test]
        public async Task Installers_RunAfterEverySceneHasLoaded()
        {
            var everythingLoaded = new List<bool>();
            var manager = new TransactionManager((scene, token) =>
            {
                everythingLoaded.Add(IsLoaded(Scenes.A) && IsLoaded(Scenes.B) && IsLoaded(Scenes.C));
                return Task.CompletedTask;
            }, DoNothing);

            await manager.MakeLoad(List(Scenes.A, Scenes.B, Scenes.C), _driver).RunAsync(CancellationToken.None);

            CollectionAssert.AreEqual(new[] { true, true, true }, everythingLoaded);
        }

        [Test]
        public async Task Installers_RunOneAtATime()
        {
            var events = new List<string>();
            var manager = new TransactionManager(async (scene, token) =>
            {
                events.Add($"start {scene.name}");
                await Task.Yield();
                events.Add($"end {scene.name}");
            }, DoNothing);

            await manager.MakeLoad(List(Scenes.A, Scenes.B), _driver).RunAsync(CancellationToken.None);

            CollectionAssert.AreEqual(new[] { "start A", "end A", "start B", "end B" }, events);
        }

        [Test]
        public async Task Installer_GetsTheLoadedScene()
        {
            string name = null;
            var wasLoaded = false;
            var manager = new TransactionManager((scene, token) =>
            {
                name = scene.name;
                wasLoaded = scene.isLoaded;
                return Task.CompletedTask;
            }, DoNothing);

            await manager.MakeLoad(List(Scenes.A), _driver).RunAsync(CancellationToken.None);

            Assert.AreEqual("A", name);
            Assert.IsTrue(wasLoaded);
        }

        [Test]
        public async Task InstallerThrows_FailsAndSkipsLaterInstallers()
        {
            var installerError = new InvalidOperationException("installer broke");
            var installed = new List<string>();
            var manager = new TransactionManager((scene, token) =>
            {
                installed.Add(scene.name);
                throw installerError;
            }, DoNothing);
            var load = manager.MakeLoad(List(Scenes.A, Scenes.B), _driver);

            var error = await RunAndCatch(load);

            Assert.IsInstanceOf<SceneTransactionException>(error);
            Assert.AreSame(installerError, error.InnerException);
            CollectionAssert.AreEqual(new[] { "A" }, installed);
            Assert.IsTrue(load.IsFaulted);

            // Nothing is rolled back: both scenes stay loaded.
            Assert.IsTrue(IsLoaded(Scenes.A));
            Assert.IsTrue(IsLoaded(Scenes.B));
        }

        // ---- Duplicate scenes ----

        [Test]
        public async Task SceneAlreadyLoaded_FailsBeforeLoadingAnything()
        {
            await LoadDirectly(Scenes.A);
            var installed = 0;
            var manager = new TransactionManager((scene, token) =>
            {
                installed++;
                return Task.CompletedTask;
            }, DoNothing);

            var error = await RunAndCatch(manager.MakeLoad(List(Scenes.B, Scenes.A), _driver));

            Assert.IsInstanceOf<SceneTransactionException>(error);
            Assert.IsFalse(IsLoaded(Scenes.B));
            Assert.AreEqual(0, installed);
        }

        [Test]
        public async Task SameSceneInTwoOverlappingLoads_SecondFails()
        {
            var manager = new TransactionManager(DoNothing, DoNothing);
            var first = manager.MakeLoad(List(Scenes.A), _driver);
            var second = manager.MakeLoad(List(Scenes.A), _driver);

            var firstRun = RunAndCatch(first); // started, not awaited yet
            var secondError = await RunAndCatch(second);
            var firstError = await firstRun;

            Assert.IsNull(firstError);
            Assert.IsInstanceOf<SceneTransactionException>(secondError);
            Assert.IsTrue(IsLoaded(Scenes.A));
        }

        // ---- Driver failures ----

        [Test]
        public async Task DriverFails_FailsWithTheSceneName()
        {
            var installed = 0;
            var manager = new TransactionManager((scene, token) =>
            {
                installed++;
                return Task.CompletedTask;
            }, DoNothing);
            var load = manager.MakeLoad(List(Scenes.A), new FailingDriver());

            var error = await RunAndCatch(load);

            Assert.IsInstanceOf<SceneTransactionException>(error);
            StringAssert.EndsWith("scenes: A.", error.Message);
            Assert.AreEqual(0, installed);
            Assert.IsTrue(load.IsFaulted);
        }

        [Test]
        public async Task DriverSucceedsWithoutLoading_Fails()
        {
            var manager = new TransactionManager(DoNothing, DoNothing);

            var error = await RunAndCatch(manager.MakeLoad(List(Scenes.A), new DoNothingDriver()));

            Assert.IsInstanceOf<SceneTransactionException>(error);
        }

        [Test]
        public async Task SceneNotInBuild_Fails()
        {
            var manager = new TransactionManager(DoNothing, DoNothing);

            var error = await RunAndCatch(manager.MakeLoad(List(Scenes.NotInBuild), _driver));

            Assert.IsInstanceOf<SceneTransactionException>(error);
            StringAssert.Contains("NotInBuild", error.Message);
        }

        [Test]
        public async Task AfterAFailedLoad_TheSameSceneCanLoadAgain()
        {
            var manager = new TransactionManager(DoNothing, DoNothing);
            await RunAndCatch(manager.MakeLoad(List(Scenes.A), new FailingDriver()));

            var error = await RunAndCatch(manager.MakeLoad(List(Scenes.A), _driver));

            Assert.IsNull(error);
            Assert.IsTrue(IsLoaded(Scenes.A));
        }

        // ---- App closing ----

        [Test]
        public async Task AppClosing_LoadsFinishButInstallersDoNotRun()
        {
            var installed = 0;
            var manager = new TransactionManager((scene, token) =>
            {
                installed++;
                return Task.CompletedTask;
            }, DoNothing);
            var appClosed = new CancellationToken(true);

            var error = await RunAndCatch(manager.MakeLoad(List(Scenes.A), _driver), appClosed);

            Assert.IsInstanceOf<OperationCanceledException>(error);
            Assert.AreEqual(0, installed);
            Assert.IsTrue(IsLoaded(Scenes.A)); // Unity can't stop a load once it has started.
        }

        // ---- Running a transaction ----

        [Test]
        public async Task RunTwice_SecondRunThrows()
        {
            var manager = new TransactionManager(DoNothing, DoNothing);
            var load = manager.MakeLoad(List(Scenes.A), _driver);
            await load.RunAsync(CancellationToken.None);

            var error = await RunAndCatch(load);

            Assert.IsInstanceOf<InvalidOperationException>(error);
        }

        [Test]
        public async Task RunWhileRunning_SecondRunThrows()
        {
            var manager = new TransactionManager(DoNothing, DoNothing);
            var load = manager.MakeLoad(List(Scenes.A), _driver);

            var firstRun = RunAndCatch(load);
            var secondError = await RunAndCatch(load);

            Assert.IsInstanceOf<InvalidOperationException>(secondError);
            Assert.IsNull(await firstRun);
        }

        [Test]
        public async Task OnFinished_FiresOnceAfterSuccess()
        {
            var manager = new TransactionManager(DoNothing, DoNothing);
            var load = manager.MakeLoad(List(Scenes.A), _driver);
            var calls = 0;
            var finishedWhenCalled = false;
            load.OnFinished += () =>
            {
                calls++;
                finishedWhenCalled = load.IsFinished;
            };

            await load.RunAsync(CancellationToken.None);

            Assert.AreEqual(1, calls);
            Assert.IsTrue(finishedWhenCalled);
        }

        [Test]
        public async Task OnFinished_DoesNotFireAfterFailure()
        {
            var manager = new TransactionManager(DoNothing, DoNothing);
            var load = manager.MakeLoad(List(Scenes.A), new FailingDriver());
            var calls = 0;
            load.OnFinished += () => calls++;

            await RunAndCatch(load);

            Assert.AreEqual(0, calls);
            Assert.IsTrue(load.IsFinished);
            Assert.IsTrue(load.IsFaulted);
        }
    }
}
