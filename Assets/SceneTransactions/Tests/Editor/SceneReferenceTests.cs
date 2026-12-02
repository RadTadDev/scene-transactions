using NUnit.Framework;

namespace RadTadDev.SceneTransactions.Tests
{
    public class SceneReferenceTests
    {
        [Test]
        public void Name_IsTheNamePassedIn()
        {
            Assert.AreEqual("Level", new SceneReference("Level").Name);
        }

        [Test]
        public void SameName_AreEqual()
        {
            var a = new SceneReference("Level");
            var b = new SceneReference("Level");

            Assert.AreEqual(a, b);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
        }

        [Test]
        public void DifferentNames_AreNotEqual()
        {
            Assert.AreNotEqual(new SceneReference("Level"), new SceneReference("Menu"));
        }

        [Test]
        public void ConvertsToItsName()
        {
            string name = new SceneReference("Level");

            Assert.AreEqual("Level", name);
        }

        [Test]
        public void NoName_ToStringIsMissing()
        {
            Assert.AreEqual("Missing", new SceneReference(null).ToString());
        }
    }
}
