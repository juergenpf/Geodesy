/* See License.md in the solution root for license information.
 * File: UtmGrid.cs
*/

using System;
using System.Globalization;

namespace Geodesy
{
    /// <summary>
    ///     The globe is partioned into Grids by the UTM projection.
    ///     This structure represents such a grid.
    /// </summary>
    public struct UtmGrid : IEquatable<UtmGrid>
    {
        private const double Delta = 1e-12;
        private const int MinZone = 1;
        private const int MaxZone = 60;
        private const int MinBand = 0;
        private const int MaxBand = 19;
        private const string BandChars = "CDEFGHJKLMNPQRSTUVWX";

        /// <summary>
        ///     The number of (horizontal) zones
        /// </summary>
        public const int NumberOfZones = MaxZone;

        /// <summary>
        ///     The number of (vertical) bands.
        /// </summary>
        public const int NumberOfBands = 1 + MaxBand;

        /// <summary>
        ///     The theoretical number of UTM Grids on the globe. Actually there are
        ///     fewer ones, because there are exceptions.  <seealso cref="NumberOfUsedGrids"/>
        /// </summary>
        public const int NumberOfGrids = MaxZone*(1 + MaxBand);

        /// <summary>
        ///     The number of UTM Grids really used. There are 3 potential combinations
        ///     in the X-Band that are an exception and not used (32X, 34X, 36X)
        /// </summary>
        public const int NumberOfUsedGrids = NumberOfGrids - 3;

        /*  Please note for the next two constant that they rely on the implement<tion of a
            default conversion from type "double" to type "Angle", assuming that the double
            is a degree value.
         */
        /// <summary>
        ///     Horizontal stepwidth for the Grids
        /// </summary>
        private static readonly Angle Xstep = 6.0;

        /// <summary>
        ///     Vertical stepwidth for the Grids
        /// </summary>
        private static readonly Angle Ystep = 8.0;

        private int _band;
        private GlobalCoordinates _llCoordinates;
        private double _mapHeight;
        private double _mapWidth;
        private UtmCoordinate _origin;
        private UtmCoordinate _southernWest;
        private int _zone;

        private UtmGrid(UtmProjection projection)
        {

            // Assign default values
            Projection = projection ?? throw new ArgumentNullException(Properties.Resource.PROJECTION_NULL);
            _origin = null;
            _southernWest = null;
            _mapHeight = 0.0;
            _mapWidth = 0.0;
            Width = Xstep;
            Height = Ystep;
            _zone = 0;
            _band = 0;
            _llCoordinates = new GlobalCoordinates();
        }

        /// <summary>
        ///     Instantiate a new UTM Grid object
        /// </summary>
        /// <param name="projection">The UTM projection this grid belongs to</param>
        /// <param name="zone">The zone of the grid</param>
        /// <param name="band">The band of the grid</param>
        /// <exception cref="ArgumentOutOfRangeException">Throw if zone or band are invalid</exception>
        /// <exception cref="ArgumentNullException">Thrown if the projection is null</exception>
        public UtmGrid(UtmProjection projection, int zone, int band) : this(projection)
        {
            SetZoneAndBandInConstructor(zone, band);
        }

        /// <summary>
        ///     Instantiate a new UTM Grid object
        /// </summary>
        /// <param name="projection">The UTM projection this grid belongs to</param>
        /// <param name="zone">The zone of the grid</param>
        /// <param name="band">The band of the grid</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if zone or band are requested</exception>
        /// <exception cref="ArgumentNullException">Thrown if the projection is null</exception>
        public UtmGrid(UtmProjection projection, int zone, char band)
            : this(projection, zone, BandChars.IndexOf(band))
        { }

        /// <summary>
        ///     Instantiate a grid by its ordinal number.
        /// </summary>
        /// <param name="projection">The UTM projection this Grid belongs to</param>
        /// <param name="ordinal">The unique ordinal number of the grid</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if the ordinal number is invalid</exception>
        public UtmGrid(UtmProjection projection, int ordinal) : this(projection)
        {
            if (ordinal < 0 || ordinal >= NumberOfGrids)
                throw new ArgumentOutOfRangeException(Properties.Resource.INVALID_ORDINAL);

            SetZoneAndBandInConstructor(1 + ordinal/NumberOfBands, ordinal%NumberOfBands);
        }

        /// <summary>
        ///     The UTM Grid for a given latitude/longitude
        /// </summary>
        /// <param name="projection">The projection to use</param>
        /// <param name="coord">Latitude/Longitude of the location</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if the latitude is out of the limits for the UTM projection</exception>
        public UtmGrid(UtmProjection projection, GlobalCoordinates coord) : this(projection)
        {
            if (coord.Latitude < projection.MinLatitude || coord.Latitude > projection.MaxLatitude)
                throw new ArgumentOutOfRangeException(Properties.Resource.INVALID_LATITUDE);

            var longitude = MercatorProjection.NormalizeLongitude(coord.Longitude).Degrees + 180.0;
            var latitude = projection.NormalizeLatitude(coord.Latitude);
            var band = (int) ((latitude - projection.MinLatitude).Degrees/Ystep.Degrees);
            if (band == NumberOfBands)
            {
                var northernLimit = projection.MinLatitude + NumberOfBands*Ystep;
                if (latitude >= northernLimit && latitude <= projection.MaxLatitude)
                    band--;
            }
            var zone = (int) (longitude/Xstep.Degrees) + 1;
            SetZoneAndBandInConstructor(zone, band, true);

            if (_zone == 31 && Band == 'V')
            {
                var delta = coord.Longitude.Degrees - _llCoordinates.Longitude.Degrees - Width.Degrees;
                if (Math.Sign(delta) != -1)
                {
                    Zone = _zone + 1;
                }
            }
            else if (Band == 'X')
            {
                if (_zone == 32 || _zone == 34 || _zone == 36)
                {
                    var delta = coord.Longitude.Degrees - CenterMeridian.Degrees;
                    if (Math.Sign(delta) == -1)
                        Zone = _zone - 1;
                    else
                        Zone = _zone + 1;
                }
            }
        }

        /// <summary>
        ///     The projection this grid belongs to
        /// </summary>
        public UtmProjection Projection { get; }

        /// <summary>
        ///     The UTM coordinates of the left corner of the wider latitude of the zone
        ///     which is the latitude closer to the aequator.
        /// </summary>
        public UtmCoordinate Origin
        {
            get
            {
                if (null == _origin)
                    ComputeFlatSize();
                return _origin;
            }
        }

        /// <summary>
        ///     The UTM coordinates of the most western corner of the w latitude of the zone
        ///     which is the latitude most southern
        /// </summary>
        public UtmCoordinate SouthernWest
        {
            get
            {
                if (null == _southernWest)
                    ComputeFlatSize();
                return _southernWest;
            }
        }

        /// <summary>
        ///     The width of this grid (in meters)
        /// </summary>
        public double MapWidth
        {
            get
            {
                if (_origin == null)
                    ComputeFlatSize();
                return _mapWidth;
            }
        }

        /// <summary>
        ///     The height of this grid (in meters)
        /// </summary>
        public double MapHeight
        {
            get
            {
                if (_origin == null)
                    ComputeFlatSize();
                return _mapHeight;
            }
        }

        /// <summary>
        ///     The UTM zone the point belongs to.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Raised if an invalid UTM zone number is specified</exception>
        public int Zone
        {
            get => _zone;
            set
            {
                if (value < MinZone || value > MaxZone)
                    throw new ArgumentOutOfRangeException(Properties.Resource.INVALID_ZONE);
                _zone = value;
                ComputeSizes();
                if (_origin != null)
                    ComputeFlatSize();
            }
        }

        /// <summary>
        ///     Get the numeric representation of the band (0 based)
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Raised if an invalid UTM band number is specified</exception>
        public int BandNr
        {
            get => _band;
            private set
            {
                if (value < MinBand || value > MaxBand)
                    throw new ArgumentOutOfRangeException(Properties.Resource.INVALID_BAND);
                _band = value;
                ComputeSizes();
                if (_origin != null)
                    ComputeFlatSize();
            }
        }

        /// <summary>
        ///     The UTM band the point belongs to.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">If the band character is out of its limits</exception>
        //TODO Check the correct Exception type
        public char Band
        {
            get => BandChars[_band];
            set => BandNr = BandChars.IndexOf(value);
        }

        /// <summary>
        ///     Width of the Grid (as an Angle)
        /// </summary>
        public Angle Width { get; private set; }

        /// <summary>
        ///     Height of the Grid (as an Angle)
        /// </summary>
        public Angle Height { get; private set; }

        /// <summary>
        ///     Unique numbering of the Grids. The most western, most southern
        ///     gets #0. Then we go north continue counting, when reaching the
        ///     northern limit we go to the lowest south of the next zone to the
        ///     east of the current one.
        /// </summary>
        public int Ordinal => (_zone - 1)*NumberOfBands + _band;

        /// <summary>
        ///     Return true is this is a northern band
        /// </summary>
        public bool IsNorthern => (_band >= NumberOfBands/2);

        private void ComputeFlatSize()
        {
            UtmCoordinate other;
            UtmCoordinate right;

            if (IsNorthern)
            {
                _origin = (UtmCoordinate)Projection.ToEuclidian(LowerLeftCorner);
                other = (UtmCoordinate) Projection.ToEuclidian(UpperLeftCorner);
                right = (UtmCoordinate) Projection.ToEuclidian(LowerRightCorner);
            }
            else
            {
                _origin = (UtmCoordinate) Projection.ToEuclidian(UpperLeftCorner);
                other = (UtmCoordinate)Projection.ToEuclidian(LowerLeftCorner);
                right = (UtmCoordinate) Projection.ToEuclidian(UpperRightCorner);
            }
            _mapHeight = Math.Abs(_origin.Y - other.Y);
            _mapWidth = Math.Abs(_origin.X - right.X);
            _southernWest = _origin;
            if (IsNorthern) return;
            _southernWest = new UtmCoordinate(_origin.Grid, _origin.X, _origin.Y - _mapHeight);
            var _ = _southernWest.ScaleFactor; // force computation
        }

        /// <summary>
        ///     Check wether or not an Ordinal number is valid
        /// </summary>
        /// <param name="ordinal">The ordinal to check</param>
        /// <returns>True if this is a valid ordinal number</returns>
        public static bool IsValidOrdinal(int ordinal)
        {
            if (ordinal < 0 || ordinal >= NumberOfGrids)
                return false;

            var zone = 1 + ordinal/NumberOfBands;
            var band = ordinal%NumberOfBands;
            return band != MaxBand || (zone != 32 && zone != 34 && zone != 36);
        }

        private void ComputeSizes()
        {
            // Intial position of the grid
            _llCoordinates = new GlobalCoordinates(
                _band*Ystep + Projection.MinLatitude,
                (_zone - 1)*Xstep + MercatorProjection.MinLongitude);

            if (_band == MaxBand)
                Height = Ystep.Degrees + 4.0;

            switch (_zone)
            {
                case 32 when Band == 'V':
                    Width += 3.0;
                    _llCoordinates.Longitude -= 3.0;
                    break;
                case 31 when Band == 'V':
                    Width -= 3.0;
                    break;
                default:
                {
                    if (_band == MaxBand)
                    {
                        if (_zone == 31 || _zone == 37)
                        {
                            Width += 3.0;
                            if (_zone == 37)
                                _llCoordinates.Longitude -= 3.0;
                        }
                        else if (_zone == 33 || _zone == 35)
                        {
                            Width += 6.0;
                            _llCoordinates.Longitude -= 3.0;
                        }
                    }

                    break;
                }
            }
        }

        private void SetZoneAndBandInConstructor(int zone, int band, bool noGridException = false)
        {
            if (!noGridException && (band == MaxBand) && (zone == 32 || zone == 34 || zone == 36))
                throw new ArgumentOutOfRangeException(Properties.Resource.GRID_EXCEPTION);

            if (zone < MinZone || zone > MaxZone)
                throw new ArgumentOutOfRangeException(Properties.Resource.INVALID_ZONE);
            _zone = zone;
            if (band < MinBand || band > MaxBand)
                throw new ArgumentOutOfRangeException(Properties.Resource.INVALID_BAND);
            _band = band;
            ComputeSizes();
        }

        /// <summary>
        ///     Check wether a point is in the grid
        /// </summary>
        /// <param name="point">The point to test</param>
        /// <returns>True if the point is inside</returns>
        public bool IsInside(GlobalCoordinates point)
        {
            var pEuclid = (UtmCoordinate) Projection.ToEuclidian(point);
            return pEuclid.Grid.Equals(this);
        }

        /// <summary>
        ///     Compare the grid to another grid for equality.
        /// </summary>
        /// <param name="other">The other grid</param>
        /// <returns>True if they are equal</returns>
        public bool Equals(UtmGrid other)
        {
            var sameProjection = Projection == null
                ? other.Projection == null
                : Projection.Equals(other.Projection);
            return sameProjection && _band == other._band && _zone == other._zone;
        }

        /// <summary>
        ///     Compare these coordinates to another object for equality.
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
        public override bool Equals(object obj)
        {
            if (!(obj is UtmGrid))
                return false;
            var other = (UtmGrid) obj;
            return ((IEquatable<UtmGrid>) this).Equals(other);
        }

        /// <summary>
        ///     Test two Grids for equality
        /// </summary>
        /// <param name="lhs">The first grid</param>
        /// <param name="rhs">The second grid</param>
        /// <returns>True if the first equals the second grid</returns>
        public static bool operator ==(UtmGrid lhs, UtmGrid rhs)
        {
            return lhs.Equals(rhs);
        }

        /// <summary>
        ///     Test two Grids for inequality
        /// </summary>
        /// <param name="lhs">The first grid</param>
        /// <param name="rhs">The second grid</param>
        /// <returns>True if the first is not equal to the second grid</returns>
        public static bool operator !=(UtmGrid lhs, UtmGrid rhs)
        {
            return !(lhs.Equals(rhs));
        }

        /// <summary>
        ///     The Hashcode
        /// </summary>
        /// <returns></returns>
        public override int GetHashCode()
        {
            unchecked
            {
                return ((Projection == null ? 0 : Projection.GetHashCode()) * 397) ^ Ordinal;
            }
        }

        /// <summary>
        ///     The culture invariant string representation of the Grid
        /// </summary>
        /// <returns>ZThe name of the Grid</returns>
        public override string ToString()
        {
            return _zone.ToString(NumberFormatInfo.InvariantInfo) + Band;
        }

        #region Corners

        /// <summary>
        ///     The latitude/longitude of the lower left corner of this grid
        /// </summary>
        public GlobalCoordinates LowerLeftCorner => _llCoordinates;

        /// <summary>
        ///     The latitude/longitude of the upper right corner of this grid
        /// </summary>
        public GlobalCoordinates UpperRightCorner =>
            new GlobalCoordinates(
                _llCoordinates.Latitude + Height - Delta,
                _llCoordinates.Longitude + Width - Delta);

        /// <summary>
        ///     The latitude/longitude of the upper left corner of this grid
        /// </summary>
        public GlobalCoordinates UpperLeftCorner =>
            new GlobalCoordinates(
                _llCoordinates.Latitude + Height - Delta,
                _llCoordinates.Longitude);

        /// <summary>
        ///     The latitude/longitude of the lower right corner of this grid
        /// </summary>
        public GlobalCoordinates LowerRightCorner =>
            new GlobalCoordinates(
                _llCoordinates.Latitude,
                _llCoordinates.Longitude + Width - Delta);

        /// <summary>
        ///     The longitude of the center of this Grid
        /// </summary>
        public Angle CenterMeridian => _llCoordinates.Longitude + Width*0.5;

        #endregion

        #region Neighbors

        /// <summary>
        ///     The western neighbor of the grid
        /// </summary>
        public UtmGrid West
        {
            get
            {
                var newZone = _zone - 1;
                if (newZone < MinZone)
                    newZone = MaxZone;
                if (_band == MaxBand && (newZone == 32 || newZone == 34 || newZone == 36))
                    newZone--;
                return new UtmGrid(Projection, newZone, _band);
            }
        }

        /// <summary>
        ///     The eastern neighbor of the grid
        /// </summary>
        public UtmGrid East
        {
            get
            {
                var newZone = _zone + 1;
                if (newZone > MaxZone)
                    newZone = MinZone;
                if (_band == MaxBand && (newZone == 32 || newZone == 34 || newZone == 36))
                    newZone++;
                return new UtmGrid(Projection, newZone, _band);
            }
        }

        /// <summary>
        ///     The northern neighbor of the grid
        /// </summary>
        /// <exception cref="GeodesyException">If there is no northern neighbor</exception>
        public UtmGrid North
        {
            get
            {
                if ((Band == 'U' && _zone == 31) || 
                    ((Band == 'W') && (_zone == 32 || _zone == 34 || _zone == 36)))
                    throw new GeodesyException(Properties.Resource.NO_UNIQUE_NORTH_NEIGHBOR);
                var newBand = _band + 1;
                if (newBand > MaxBand)
                    throw new GeodesyException(Properties.Resource.NO_NORTH_NEIGHBOR);
                return new UtmGrid(Projection, _zone, newBand);
            }
        }

        /// <summary>
        ///     The southern neighbor of the grid
        /// </summary>
        /// <exception cref="GeodesyException">If there is no southern neighbor</exception>
        public UtmGrid South
        {
            get
            {
                if ((Band=='W' && _zone==31) || ((Band=='X') && _zone>=31 && _zone <=37))
                    throw new GeodesyException(Properties.Resource.NO_UNIQUE_SOUTH_NEIGHBOR);
                var newBand = _band - 1;
                if (newBand < MinBand)
                    throw new GeodesyException(Properties.Resource.NO_SOUTH_NEIGHBOR);
                return new UtmGrid(Projection, _zone, newBand);
            }
        }

        #endregion
    }
}