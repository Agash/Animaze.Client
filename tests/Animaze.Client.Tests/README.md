# Tests

```bash
dotnet test --solution Animaze.Client.slnx --filter "TestCategory!=Integration"
```

`LiveTests` runs against a real Animaze on this computer and leaves it as it was. Turn on its API (Settings, Animaze
API) and load the avatar Fluffo, which has poses, special actions and idle animations. Save a
quickscene and give it a name; the test saves over it. Test one framework at a time, as
the runs share the program.

```bash
ANIMAZE_LIVE_TESTS=1 dotnet test --project tests/Animaze.Client.Tests -f net11.0 --filter "TestCategory=Integration"
```
