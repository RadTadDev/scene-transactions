using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RadTadDev.Logger;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RadTadDev.SceneTransactions.Tests
{
    public class TestBase
    {
        private LogLevel _previousLogLevel;

        protected List<SceneReference> List(params SceneReference[] scenes) => scenes.ToList();

        /// <summary>
        /// An installer or uninstaller that does nothing.
        /// </summary>
        protected static Task DoNothing(Scene scene, CancellationToken token) => Task.CompletedTask;

        /// <summary>
        /// Runs a transaction and returns the exception it threw, or null if it succeeded.
        /// </summary>
        /// <remarks>
        /// Don't use NUnit's Assert.ThrowsAsync here: it blocks the main thread, so scene loads never finish.
        /// </remarks>
        protected static async Task<Exception> RunAndCatch(Transaction transaction, CancellationToken token = default)
        {
            try
            {
                await transaction.RunAsync(token);
                return null;
            }
            catch (Exception e)
            {
                return e;
            }
        }

        /// <summary>
        /// Loads scenes straight through Unity, without a transaction, to set up a test.
        /// </summary>
        protected static async Task LoadDirectly(params SceneReference[] scenes)
        {
            foreach (var scene in scenes)
            {
                var operation = SceneManager.LoadSceneAsync(scene.Name, LoadSceneMode.Additive);

                while (!operation.isDone)
                {
                    await Task.Yield();
                }
            }
        }

        protected static bool IsLoaded(SceneReference scene) => SceneManager.GetSceneByName(scene.Name).isLoaded;

        /// <summary>
        /// Failed transactions log their exception, and Unity fails a test on any error log. The tests check the
        /// thrown exception instead, so the logger is silenced while they run.
        /// </summary>
        [SetUp]
        public void SilenceLogger()
        {
            _previousLogLevel = Log.MinimumLevel;
            Log.MinimumLevel = LogLevel.None;
        }

        /// <summary>
        /// Unloads any test scene a test left behind, so every test starts with none loaded.
        /// </summary>
        [TearDown]
        public async Task UnloadTestScenes()
        {
            Log.MinimumLevel = _previousLogLevel;

            if (!Application.isPlaying)
            {
                return;
            }

            foreach (var reference in Scenes.All)
            {
                var scene = SceneManager.GetSceneByName(reference.Name);

                if (!scene.IsValid())
                {
                    continue;
                }

                var operation = SceneManager.UnloadSceneAsync(scene);

                while (operation != null && !operation.isDone)
                {
                    await Task.Yield();
                }
            }
        }
    }
}
