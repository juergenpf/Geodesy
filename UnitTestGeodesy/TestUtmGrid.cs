/* See License.md in the solution root for license information.
 * File: TestUtmGrid.cs
*/
using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Geodesy;

namespace UnitTestGeodesy
{
    [TestClass]
    public class TestUtmGrid
    {
        UtmProjection utm = new UtmProjection();

        private void validateCorners(UtmGrid g)
        {
            var id = g.ToString();
            Assert.AreEqual(id,new UtmGrid(utm,g.LowerLeftCorner).ToString());
            Assert.AreEqual(id,new UtmGrid(utm,g.LowerRightCorner).ToString());
            Assert.AreEqual(id,new UtmGrid(utm, g.UpperLeftCorner).ToString());
            Assert.AreEqual(id,new UtmGrid(utm, g.UpperRightCorner).ToString());
            Assert.AreEqual(id, g.SouthernWest.Grid.ToString());
        }

        [TestMethod]
        public void TestNorwayAndSvalbardZoneExceptions()
        {
            // Zone assignments checked against https://gpscoordinatesonline.com/guides/norway-svalbard-utm-zones/
            Assert.AreEqual("32V", new UtmGrid(utm, new GlobalCoordinates(60.0, 5.0)).ToString());
            Assert.AreEqual("31U", new UtmGrid(utm, new GlobalCoordinates(55.0, 5.0)).ToString());
            Assert.AreEqual("33X", new UtmGrid(utm, new GlobalCoordinates(78.0, 10.0)).ToString());
            Assert.AreEqual("32W", new UtmGrid(utm, new GlobalCoordinates(71.999, 10.0)).ToString());
        }

        [TestMethod]
        public void TestEquatorAndUtmLatitudeLimits()
        {
            var equator = (UtmCoordinate)utm.ToEuclidian(new GlobalCoordinates(0.0, 9.0));
            Assert.AreEqual("32N", equator.Grid.ToString());
            Assert.AreEqual(500000.0, equator.X, 1e-8);
            Assert.AreEqual(0.0, equator.Y, 1e-8);

            var southernLimit = (UtmCoordinate)utm.ToEuclidian(new GlobalCoordinates(-80.0, 9.0));
            Assert.AreEqual("32C", southernLimit.Grid.ToString());
            Assert.IsTrue(double.IsFinite(southernLimit.X));
            Assert.IsTrue(double.IsFinite(southernLimit.Y));

            var northernLimit = (UtmCoordinate)utm.ToEuclidian(new GlobalCoordinates(84.0, 3.0));
            Assert.AreEqual("31X", northernLimit.Grid.ToString());
            Assert.IsTrue(double.IsFinite(northernLimit.X));
            Assert.IsTrue(double.IsFinite(northernLimit.Y));
        }

        [TestMethod]
        public void TestConstructor1()
        {
            var g = new UtmGrid(utm, 1, 'C');
            Assert.AreEqual(g.LowerLeftCorner.Longitude,-180);
            Assert.AreEqual(g.LowerLeftCorner.Latitude,utm.MinLatitude);
            Assert.AreEqual(g.Width,6.0);
            validateCorners(g);
        }

        [TestMethod]
        public void TestConstructor2()
        {
            var g = new UtmGrid(utm, 1, 'X');
            Assert.AreEqual(g.LowerLeftCorner.Longitude, -180);
            Assert.AreEqual(g.LowerLeftCorner.Latitude, utm.MaxLatitude - g.Height);
            Assert.AreEqual(g.Height,12.0);
            Assert.AreEqual(g.Width,6.0);
            validateCorners(g);
        }

        [TestMethod]
        public void TestConstructor3()
        {
            var loc = new GlobalCoordinates(utm.MaxLatitude + 1.0, 0);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new UtmGrid(utm, loc));
        }

        [TestMethod]
        public void TestConstructor4()
        {
            var loc = new GlobalCoordinates(utm.MaxLatitude, 0);
            var g = new UtmGrid(utm, loc);
            Assert.IsTrue(true);
            validateCorners(g);
        }

        [TestMethod]
        public void TestConstructor5()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new UtmGrid(utm, 0, 'C'));
        }

        [TestMethod]
        public void TestConstructor6()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new UtmGrid(utm, 1, 'A'));
        }

        [TestMethod]
        public void TestConstructor7()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new UtmGrid(null, 1, 'C'));
        }

        [TestMethod]
        public void TestConstructor8()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
                new UtmGrid(utm, UtmGrid.NumberOfGrids + 1));
        }

        [TestMethod]
        public void TestConstructor_32X()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new UtmGrid(utm, 32, 'X'));
        }

        [TestMethod]
        public void TestConstructor_34X()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new UtmGrid(utm, 34, 'X'));
        }

        [TestMethod]
        public void TestConstructor_36X()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new UtmGrid(utm, 36, 'X'));
        }

        [TestMethod]
        public void TestConstructor_32V()
        {
            var g = new UtmGrid(utm, 32, 'V');
            Assert.AreEqual(g.Width,9.0);
            Assert.AreEqual(g.BandNr,17);
            validateCorners(g);
        }

        [TestMethod]
        public void TestConstructor_31V()
        {
            var g = new UtmGrid(utm, 31, 'V');
            Assert.AreEqual(g.Width, 3.0);
            Assert.AreEqual(g.BandNr,17);
            var l = g.LowerLeftCorner;
            // 4 degrees east of lower left is normally in the same grid
            // but not so in 31V
            l.Longitude += 4.0;
            var g2 = new UtmGrid(utm, l);
            Assert.AreEqual(g2.ToString(),"32V");
            Assert.AreEqual(g2.BandNr, 17);
            validateCorners(g);
            validateCorners(g2);
        }

        [TestMethod]
        public void TestConstructor_31X()
        {
            var g = new UtmGrid(utm, 31, 'X');
            Assert.AreEqual(g.Width, 9.0);
            var l = g.LowerLeftCorner;
            // Going a little more than width should bring us 
            // into the next zone 32, but not in this band
            l.Longitude += g.Width + 1.0;
            var g2 = new UtmGrid(utm, l);
            Assert.AreEqual(g2.ToString(),"33X");
            validateCorners(g);
            validateCorners(g2);
        }

        [TestMethod]
        public void TestConstructor_37X()
        {
            var g = new UtmGrid(utm, 37, 'X');
            Assert.AreEqual(g.Width, 9.0);
            validateCorners(g);
        }

        [TestMethod]
        public void TestConstructor_33X()
        {
            var g = new UtmGrid(utm, 33, 'X');
            Assert.AreEqual(g.Width, 12.0);
            var l = g.LowerRightCorner;
            l.Longitude += 1.0;
            var g2 = new UtmGrid(utm, l);
            Assert.AreEqual(g2.ToString(),"35X");
            validateCorners(g);
            validateCorners(g2);
        }

        [TestMethod]
        public void TestConstructor_35X()
        {
            var g = new UtmGrid(utm, 35, 'X');
            Assert.AreEqual(g.Width, 12.0);
            var l = g.LowerRightCorner;
            l.Longitude += 1.0;
            var g2 = new UtmGrid(utm, l);
            Assert.AreEqual(g2.ToString(), "37X");
            validateCorners(g);
            validateCorners(g2);
        }

        [TestMethod]
        public void TestCorners()
        {
            var g = new UtmGrid(utm, 32, 'U');
            var glrc = new UtmGrid(utm, g.LowerRightCorner);
            Assert.AreEqual(glrc.ToString(),"32U");
            var gulc = new UtmGrid(utm, g.UpperLeftCorner);
            Assert.AreEqual(gulc.ToString(), "32U");
            var gurc = new UtmGrid(utm, g.UpperRightCorner);
            Assert.AreEqual(gurc.ToString(), "32U");
            validateCorners(g);
        }

        [TestMethod]
        public void TestOrdinal()
        {
            var g = new UtmGrid(utm, 32, 'U');
            int ord = g.Ordinal;
            var g2 = new UtmGrid(utm, ord);
            Assert.AreEqual(g,g2);
            Assert.AreEqual(g.GetHashCode(), g2.GetHashCode());
            validateCorners(g);
            validateCorners(g2);
        }

        [TestMethod]
        public void TestOrdinal2()
        {
            for (int ord = 0; ord < 1200; ord++)
            {
                if (UtmGrid.IsValidOrdinal(ord))
                {
                    var g = new UtmGrid(utm, ord);
                    Assert.AreEqual(g.Ordinal, ord);
                }
            }
        }

        [TestMethod]
        public void TestBandSetter()
        {
            var g0 = new UtmGrid(utm, 32, 'U');
            var g = new UtmGrid(utm, 32, 'U');
            g.Band = 'V';
            Assert.AreEqual(g.ToString(),"32V");
            Assert.AreEqual(g.LowerLeftCorner.Latitude - g0.LowerLeftCorner.Latitude,g0.Height);
            validateCorners(g);
        }

        [TestMethod]
        public void TestZoneSetter()
        {
            var g0 = new UtmGrid(utm, 32, 'U');
            var g = new UtmGrid(utm, 32, 'U');
            g.Zone = 33;
            Assert.AreEqual(g.ToString(), "33U");
            Assert.AreEqual(g.LowerLeftCorner.Longitude - g0.LowerLeftCorner.Longitude, g0.Width);
            validateCorners(g);
        }

        [TestMethod]
        public void TestOriginCompute()
        {
            var g = new UtmGrid(utm, 32, 'U');
            var o = g.Origin;
            Assert.AreEqual(o.Projection,utm);
            Assert.AreEqual(o.Grid.ToString(),"32U");
            Assert.IsTrue(Math.Abs(o.ScaleFactor - 1.0) < 0.001);
            validateCorners(g);
        }

        [TestMethod]
        public void ValidateAllGridsCorners()
        {
            double maxHeight = double.MinValue;
            double maxWidth = double.MinValue;
            double minWidth = double.MaxValue;
            double minHeight = double.MaxValue;

            UtmGrid G = new UtmGrid(utm,1,'C');
            for (int zone = 1; zone <= UtmGrid.NumberOfZones; zone++)
            {
                for (int band = 0; band < UtmGrid.NumberOfBands; band++)
                {
                    bool valid = true;
                    try
                    {
                        G = new UtmGrid(utm, zone, band);
                    }
                    catch (Exception)
                    { valid = false; }
                    if (valid)
                    {
                        validateCorners(G);
                        minWidth = Math.Min(minWidth, G.MapWidth);
                        maxWidth = Math.Max(maxWidth, G.MapWidth);
                        minHeight = Math.Min(minHeight, G.MapHeight);
                        maxHeight = Math.Max(maxHeight, G.MapHeight);
                    }
                }
            }
            Assert.IsTrue(maxHeight >= minHeight && minHeight > 0.0);
            Assert.IsTrue(maxWidth >= minWidth && minWidth > 0.0);
        }

        [TestMethod]
        public void TestEquals1()
        {
            string s = "123";
            var g = new UtmGrid(utm, 1, 'C');
            Assert.IsFalse(g.Equals(s));
        }

        [TestMethod]
        public void TestEquals2()
        {
            var g1 = new UtmGrid(utm, 1, 'C');
            var g2 = new UtmGrid(utm, 1, 'D');
            g2.Band = 'C';
            Assert.IsTrue(g1.Equals(g2));
        }

        [TestMethod]
        public void TestEquality()
        {
            var g1 = new UtmGrid(utm, 1, 'C');
            var g2 = new UtmGrid(utm, 1, 'D');
            g2.Band = 'C';
            Assert.IsTrue(g1==g2);
        }

        [TestMethod]
        public void TestInEquality()
        {
            var g1 = new UtmGrid(utm, 1, 'C');
            var g2 = new UtmGrid(utm, 1, 'D');
            Assert.IsTrue(g1 != g2);
        }

        [TestMethod]
        public void TestNeighbors()
        {
            var g = new UtmGrid(utm,Constants.MyHome);
            Assert.IsTrue(g.Band=='U' && g.Zone==32);
            var n = g.North;
            Assert.IsTrue(n.Band == 'V' && n.Zone == 32);
            var s = g.South;
            Assert.IsTrue(s.Band == 'T' && s.Zone == 32);
            var w = g.West;
            Assert.IsTrue(w.Band == 'U' && w.Zone == 31);
            var e = g.East;
            Assert.IsTrue(e.Band == 'U' && e.Zone == 33);
        }

        [TestMethod]
        public void TestNorth1()
        {
            var g = new UtmGrid(utm, 31, 'U');
            Assert.ThrowsExactly<GeodesyException>(() => { var n = g.North; });
        }
    
        [TestMethod]
        public void TestNorth2()
        {
            var g = new UtmGrid(utm, 32, 'W');
            Assert.ThrowsExactly<GeodesyException>(() => { var n = g.North; });
        }

        [TestMethod]
        public void TestNorth3()
        {
            var g = new UtmGrid(utm, 34, 'W');
            Assert.ThrowsExactly<GeodesyException>(() => { var n = g.North; });
        }

        [TestMethod]
        public void TestNorth4()
        {
            var g = new UtmGrid(utm, 36, 'W');
            Assert.ThrowsExactly<GeodesyException>(() => { var n = g.North; });
        }

        [TestMethod]
        public void TestNorth5()
        {
            var g = new UtmGrid(utm, 1, 'X');
            Assert.ThrowsExactly<GeodesyException>(() => { var n = g.North; });
        }

        [TestMethod]
        public void TestSouth1()
        {
            var g = new UtmGrid(utm, 31, 'W');
            Assert.ThrowsExactly<GeodesyException>(() => { var n = g.South; });
        }

        [TestMethod]
        public void TestSouth2()
        {
            var g = new UtmGrid(utm, 31, 'X');
            Assert.ThrowsExactly<GeodesyException>(() => { var n = g.South; });
        }

        [TestMethod]
        public void TestSouth3()
        {
            var g = new UtmGrid(utm, 33, 'X');
            Assert.ThrowsExactly<GeodesyException>(() => { var n = g.South; });
        }

        [TestMethod]
        public void TestSouth4()
        {
            var g = new UtmGrid(utm, 35, 'X');
            Assert.ThrowsExactly<GeodesyException>(() => { var n = g.South; });
        }

        [TestMethod]
        public void TestSouth5()
        {
            var g = new UtmGrid(utm, 37, 'X');
            Assert.ThrowsExactly<GeodesyException>(() => { var n = g.South; });
        }

        [TestMethod]
        public void TestSouth6()
        {
            var g = new UtmGrid(utm, 37, 'C');
            Assert.ThrowsExactly<GeodesyException>(() => { var n = g.South; });
        }
    }
}
