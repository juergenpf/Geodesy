/* See License.md in the solution root for license information.
 * File: TestUtmProjection.cs
*/
using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Geodesy;

namespace UnitTestGeodesy
{
    [TestClass]
    public class TestUtmProjection
    {
        private UtmProjection utm = new UtmProjection();

        [TestMethod]
        public void TestMyHome()
        {
            var e = (UtmCoordinate)utm.ToEuclidian(Constants.MyHome);
            // Reference Computation from http://www.earthpoint.us/Convert.aspx
            Assert.AreEqual(e.ToString(), "32U 485577 5521521");
        }

        [TestMethod]
        public void TestInversion()
        {
            var e = (UtmCoordinate)utm.ToEuclidian(Constants.MyHome);
            var c = utm.FromEuclidian(e); 
            Assert.IsTrue(c.IsApproximatelyEqual(Constants.MyHome, 0.000000001));
        }

        [TestMethod]
        public void TestProjectionMatchesIndependentWgs84References()
        {
            // Reference values: https://www.streamterrain.com/utm-zone-calculator
            var paris = (UtmCoordinate)utm.ToEuclidian(new GlobalCoordinates(48.8566, 2.3522));
            Assert.AreEqual(452482.5, paris.X, 0.1);
            Assert.AreEqual(5411717.2, paris.Y, 0.1);

            var sydney = (UtmCoordinate)utm.ToEuclidian(new GlobalCoordinates(-33.8688, 151.2093));
            Assert.AreEqual(334368.6, sydney.X, 0.1);
            Assert.AreEqual(6250948.3, sydney.Y, 0.1);
        }

        [TestMethod]
        public void TestSouthernHemisphereInversionAndMeridianConvergence()
        {
            var source = new GlobalCoordinates(-45.0, 8.0);
            var utmCoordinate = (UtmCoordinate)utm.ToEuclidian(source);
            var result = utm.FromEuclidian(utmCoordinate);

            Assert.IsTrue(result.IsApproximatelyEqual(source, 1e-9));
            Assert.IsTrue(Math.Abs(utmCoordinate.MeridianConvergence.Degrees -
                                   utm.MeridianConvergence(source).Degrees) < 1e-9);
        }

        [TestMethod]
        public void TestInverseRejectsCoordinatesFromAnotherProjection()
        {
            var otherProjection = new UtmProjection();
            otherProjection.ReferenceMeridian = 1.0;
            var point = new UtmCoordinate(new UtmGrid(otherProjection, 32, 'U'), 500000, 5500000);

            Assert.ThrowsExactly<ArgumentException>(() => utm.FromEuclidian(point));
        }

        [TestMethod]
        public void TestProjectionRejectsNonFiniteCoordinates()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => utm.ToEuclidian(new GlobalCoordinates(double.NaN, 0.0)));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => utm.ToEuclidian(new GlobalCoordinates(0.0, double.PositiveInfinity)));

            var point = (UtmCoordinate)utm.ToEuclidian(new GlobalCoordinates(0.0, 0.0));
            point.X = double.NegativeInfinity;
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => utm.FromEuclidian(point));
        }

        [TestMethod]
        public void TestEquals1()
        {
            string s = "123";
            Assert.IsFalse(utm.Equals(s));
        }

        [TestMethod]
        public void TestEquals2()
        {
            var utm2 = new UtmProjection();
            Assert.IsTrue(utm.Equals(utm2));
            Assert.IsTrue(((object)utm).Equals(utm2));
            Assert.AreEqual(utm.GetHashCode(), utm2.GetHashCode());
            Assert.IsFalse(utm.Equals(new SphericalMercatorProjection()));
        }

        [TestMethod]
        public void TestUtmCoordinateEqualityIsSymmetric()
        {
            var grid = new UtmGrid(utm, 32, 'U');
            var coordinate = new UtmCoordinate(grid, 500000, 5500000);
            var sameCoordinate = new UtmCoordinate(grid, 500000, 5500000);
            var differentGrid = new UtmCoordinate(new UtmGrid(utm, 33, 'U'), 500000, 5500000);
            EuclidianCoordinate baseCoordinate = new EuclidianCoordinate(utm, 500000, 5500000);

            Assert.IsTrue(coordinate.Equals(sameCoordinate));
            Assert.AreEqual(coordinate.GetHashCode(), sameCoordinate.GetHashCode());
            Assert.IsFalse(coordinate.Equals(differentGrid));
            Assert.IsFalse(coordinate.Equals(baseCoordinate));
            Assert.IsFalse(baseCoordinate.Equals(coordinate));
        }
    }
}
