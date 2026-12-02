namespace RadTadDev.SceneTransactions.Tests
{
    /// <summary>
    /// The test scenes in Tests/Scenes. They must be in the build profile's scene list.
    /// </summary>
    public static class Scenes
    {
        public static readonly SceneReference A = new("A");
        public static readonly SceneReference B = new("B");
        public static readonly SceneReference C = new("C");
        public static readonly SceneReference D = new("D");
        public static readonly SceneReference E = new("E");

        /// <summary>
        /// A scene that does not exist, for testing failures.
        /// </summary>
        public static readonly SceneReference NotInBuild = new("NotInBuild");

        public static readonly SceneReference[] All = { A, B, C, D, E };
    }
}
