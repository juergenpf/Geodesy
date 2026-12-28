/* See License.md in the solution root for license information.
 * File: TestMercatorProjection.cs
*/
using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Geodesy;

namespace UnitTestGeodesy
{
    [TestClass]
    public class TestMercatorProjection
    {
        [TestMethod]
        public void TestProjectionRejectsNonFiniteCoordinatesAndForeignPoints()
        {
            var projection = new EllipticalMercatorProjection();
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => projection.ToEuclidian(new GlobalCoordinates(double.NaN, 0.0)));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => projection.LatitudeToY(double.PositiveInfinity));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => projection.XyToGlobalCoordinates(0.0, double.NegativeInfinity));

            var foreignPoint = new SphericalMercatorProjection().ToEuclidian(new GlobalCoordinates(0.0, 0.0));
            Assert.ThrowsExactly<ArgumentException>(() => projection.FromEuclidian(foreignPoint));
        }

        [TestMethod]
        public void TestLoxodromeToOffice()
        {
            var proj = new EllipticalMercatorProjection();
            double mercatorRhumDistance;
            Angle bearing;
            var path = proj.CalculatePath(
                Constants.MyHome, 
                Constants.MyOffice,
                out mercatorRhumDistance,
                out bearing,3);
            // The reference values are computed with 
            // http://onboardintelligence.com/RL_Lat1Long1Lat2Long2.aspx
            // (Set the high precision options in the dialog!)
            Assert.AreEqual(Math.Round(mercatorRhumDistance),43233);
            Assert.AreEqual(Math.Round(bearing.Degrees*10)/10,342.2);
        }
    }
}
