/* See License.md in the solution root for license information.
 * File: TestUtmGrid.cs
*/
using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Geodesy;

namespace UnitTestGeodesy
{
    [TestClass]
    public class TestSouthWestUtm
    {
        UtmProjection utm = new UtmProjection();

        private void validateCorners(UtmGrid g)
        {
            Assert.AreEqual(g.ToString(), new UtmGrid(utm, g.LowerRightCorner).ToString());
            Assert.AreEqual(g.ToString(), new UtmGrid(utm, g.UpperLeftCorner).ToString());
            Assert.AreEqual(g.ToString(), new UtmGrid(utm, g.UpperRightCorner).ToString());
        }

        [TestMethod]
        public void TestCorners()
        {
            var lon = -54.45576937839619;
            var lat = -34.6821341916981;
            var point = new GlobalCoordinates(lat,lon);

            var meshsize = 500;
            var mesh = new GlobalMesh(meshsize);
            
            var meshnumber = mesh.MeshNumber(point);
            var utmOrig = mesh.Projection.ToEuclidian(point);
            var utmCenter = mesh.CenterOf(meshnumber);
            var coord2 = utmCenter.Projection.FromEuclidian(utmCenter);
            var dist = mesh.Projection.EuclidianDistance(utmOrig, utmCenter);
            var maxdist = Math.Sqrt(2.0) * meshsize / 2.0;
            Assert.IsTrue(dist <= maxdist);
        }

        [TestMethod]
        public void TestCorners2()
        {
            var lon = -53.99794214925209;
            var lat = -34.294867926801025;
            var point = new GlobalCoordinates(lat, lon);

            var meshsize = 500;
            var mesh = new GlobalMesh(meshsize);

            var meshnumber = mesh.MeshNumber(point);
            var utmOrig = mesh.Projection.ToEuclidian(point);
            var utmCenter = mesh.CenterOf(meshnumber);
            var coord2 = utmCenter.Projection.FromEuclidian(utmCenter);
            var dist = mesh.Projection.EuclidianDistance(utmOrig, utmCenter);
            var maxdist = Math.Sqrt(2.0) * meshsize / 2.0;
            Assert.IsTrue(dist <= maxdist);
        }

        [TestMethod]
        public void TestCorners3()
        {
            var meshsize = 500;
            var mesh = new GlobalMesh(meshsize);
            var cell = mesh.Grid(2205852658);
            var cell2 = mesh.Grid(2286221868);
            Assert.IsTrue(UtmGrid.IsValidOrdinal(cell.Ordinal));
            Assert.IsTrue(UtmGrid.IsValidOrdinal(cell2.Ordinal));
        }

        [TestMethod]
        public void TestAllGridBlocksUseAssignedUtmGrids()
        {
            var mesh = new GlobalMesh(500);
            for (var gridIndex = 0; gridIndex < UtmGrid.NumberOfUsedGrids; gridIndex++)
            {
                var firstMesh = gridIndex * mesh.Count;
                var grid = mesh.Grid(firstMesh);
                Assert.IsTrue(UtmGrid.IsValidOrdinal(grid.Ordinal));
                Assert.AreEqual(grid.Ordinal, mesh.Grid(firstMesh + mesh.Count - 1).Ordinal);
            }
        }
    }

}
