# Scene Transactions

`com.radtaddev.scenetransactions` &middot; see the repository README for installation and development notes.

Load or unload a group of scenes as one unit. The scenes in a transaction load (or unload) in parallel, and
your installer (or uninstaller) runs once per scene, one at a time, in the order you listed them.

## Quick start

```csharp
using System.Threading;
using System.Threading.Tasks;
using RadTadDev.SceneTransactions;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelLoader : MonoBehaviour
{
    [SerializeField] private SceneReference[] _scenes;

    private readonly DefaultDriver _driver = new();
    private TransactionManager _transactions;

    private void Awake()
    {
        _transactions = new TransactionManager(Install, Uninstall);
    }

    public async Task LoadAsync()
    {
        var load = _transactions.MakeLoad(_scenes, _driver);
        await load.RunAsync(Application.exitCancellationToken);
    }

    public async Task UnloadAsync()
    {
        var unload = _transactions.MakeUnload(_scenes, _driver);
        await unload.RunAsync(Application.exitCancellationToken);
    }

    private static Task Install(Scene scene, CancellationToken token)
    {
        // Every scene in the transaction is loaded by now. Set this one up.
        return Task.CompletedTask;
    }

    private static Task Uninstall(Scene scene, CancellationToken token)
    {
        // Every scene in the transaction is still loaded. Tear this one down.
        return Task.CompletedTask;
    }
}
```

## How a transaction runs

**Load**

1. Checks every scene. If any is already loaded, or is part of another running transaction, it fails before
   anything starts.
2. The driver loads every scene at the same time.
3. The installer runs for each scene in list order. Each one finishes before the next starts.

**Unload**

1. Checks every scene. If any isn't loaded, or is part of another running transaction, it fails before
   anything starts.
2. The uninstaller runs for each scene in list order. Each one finishes before the next starts.
3. The driver unloads every scene at the same time.

## Rules

- **A failure is a bug.** If a driver, installer or uninstaller throws, `RunAsync` throws a
  `SceneTransactionException` that wraps the original error, logs it and sets `IsFaulted`. Fix the cause
  instead of catching it.
- **Nothing is rolled back.** If an installer fails, the scenes stay loaded.
- **One scene, one transaction.** A scene can't be loaded twice, and it can't be in two transactions at the
  same time. Scenes are matched by name, so two scene files can't share a name.
- **A transaction runs once.** Calling `RunAsync` a second time throws `InvalidOperationException`, even if the
  first run failed. Make a new transaction instead.
- **`OnFinished` fires only on success.** `IsFinished` becomes true either way.
- **Bad arguments throw right away.** `MakeLoad` and `MakeUnload` throw for a null or empty list, a null
  entry, the same scene twice, or a null driver, installer or uninstaller.

## The app close token

`RunAsync` takes a token that should cancel only when the app quits or Play mode exits, such as
`Application.exitCancellationToken`. Don't use it to cancel a transaction. Once it's cancelled, the
transaction stops before its next installer or uninstaller and throws `OperationCanceledException`. Scenes are
left as they are, because Unity can't stop a load or unload partway through.

## Scene references

Use `SceneReference` for scene fields. The Inspector shows a scene asset slot, and the reference stores the
scene's name for use at runtime. The name updates if you rename the scene file. The slot warns you if the scene
is missing, isn't in the active build profile, or is disabled there.

From code, make one by name: `new SceneReference("Level1")`.

## Drivers

A driver does the actual loading and unloading. `DefaultDriver` uses `SceneManager` to load scenes additively.
To load another way, subclass `TransactionDriver` and implement `LoadAsync` and `UnloadAsync`:

- Return a task that completes once the scene is fully loaded or unloaded.
- Throw if it can't be done.
- A loaded scene must show up in `SceneManager` under its name. The transaction checks this after loading and
  fails if it doesn't.

## Layout

| Folder | Contents |
| --- | --- |
| `Runtime/` | Runtime code (`RadTadDev.SceneTransactions`) |
| `Editor/` | Editor-only code (`RadTadDev.SceneTransactions.Editor`) |
| `Tests/Editor`, `Tests/Runtime` | Edit mode and play mode tests |
| `Tests/Mocks` | Helpers shared by the tests: `TestBase`, fake drivers and the test scene list |
| `Tests/Scenes` | Test scenes `A` to `E`. They must stay in the build profile's scene list. |
| `Documentation~/` | Package documentation (hidden from Unity) |
