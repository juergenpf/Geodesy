/* This code has been slightly modified and adapted by Jürgen Pfeifer
 * The orginal work is by:
 * 
 * Gavaghan.Geodesy by Mike Gavaghan
 * 
 * http://www.gavaghan.org/blog/free-source-code/geodesy-library-vincentys-formula/
 * 
 * This code may be freely used and modified on any personal or professional
 * project.  It comes with no warranty.
 *
 */

using System;
using System.Text;
using Geodesy.Extensions;

namespace Geodesy
{
    /// <summary>
    ///     Encapsulation of latitude and longitude coordinates on a globe.  Negative
    ///     latitude is southern hemisphere.  Negative longitude is western hemisphere.
    ///     Any angle may be specified for longtiude and latitude, but all angles will
    ///     be canonicalized such that:
    ///     -90 &lt;= latitude &lt;= +90
    ///     -180 &lt; longitude &lt;= +180
    /// </summary>  
    public struct GlobalCoordinates : IComparable<GlobalCoordinates>, IEquatable<GlobalCoordinates>
    {
        /// <summary>Latitude.  Negative latitude is southern hemisphere.</summary>
        private Angle _mLatitude;

        /// <summary>Longitude.  Negative longitude is western hemisphere.</summary>
        private Angle _mLongitude;

        /// <summary>
        ///     Construct a new GlobalCoordinates.  Angles will be canonicalized.
        /// </summary>
        /// <param name="latitude">latitude</param>
        /// <param name="longitude">longitude</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when either angle is not finite.</exception>
        public GlobalCoordinates(Angle latitude, Angle longitude)
        {
            ValidateFinite(latitude, nameof(latitude));
            ValidateFinite(longitude, nameof(longitude));
            _mLatitude = latitude;
            _mLongitude = longitude;
            Canonicalize();
        }

        /// <summary>
        ///     Get/set latitude.  The latitude value will be canonicalized (which might
        ///     result in a change to the longitude). Negative latitude is southern hemisphere.
        /// </summary>
        public Angle Latitude
        {
            get => _mLatitude;
            set
            {
                ValidateFinite(value, nameof(value));
                _mLatitude = value;
                Canonicalize();
            }
        }

        /// <summary>
        ///     Get/set longitude.  The longitude value will be canonicalized. Negative
        ///     longitude is western hemisphere.
        /// </summary>
        public Angle Longitude
        {
            get => _mLongitude;
            set
            {
                ValidateFinite(value, nameof(value));
                _mLongitude = value;
                Canonicalize();
            }
        }

        /// <summary>
        ///     The coordinates of the Antipode of this point
        /// </summary>
        public GlobalCoordinates Antipode => new GlobalCoordinates(
                    -_mLatitude.Degrees,
                    -Math.Sign(_mLongitude.Degrees)*(180.0 - Math.Abs(_mLongitude.Degrees)));

        /// <summary>
        ///     Compare these coordinates to another set of coordiates.  Western
        ///     longitudes are less than eastern logitudes.  If longitudes are equal,
        ///     then southern latitudes are less than northern latitudes.
        /// </summary>
        /// <param name="other">instance to compare to</param>
        /// <returns>-1, 0, or +1 as per IComparable contract</returns>
        public int CompareTo(GlobalCoordinates other)
        {
            var longitudeComparison = _mLongitude.CompareTo(other._mLongitude);
            return longitudeComparison != 0
                ? longitudeComparison
                : _mLatitude.CompareTo(other._mLatitude);
        }

        /// <summary>
        ///     Canonicalize the current latitude and longitude values such that:
        ///     -90 &lt;= latitude &lt;= +90
        ///     -180 &lt; longitude &lt;= +180
        ///     Input angles must be finite.
        /// </summary>
        private static void ValidateFinite(Angle angle, string parameterName)
        {
            if (double.IsNaN(angle.Degrees) || double.IsInfinity(angle.Degrees))
                throw new ArgumentOutOfRangeException(parameterName, "Coordinate values must be finite.");
        }

        private void Canonicalize()
        {
            var latitude = _mLatitude.Degrees;
            var longitude = _mLongitude.Degrees;

            latitude = (latitude + 180)%360;
            if (latitude.IsNegative()) latitude += 360;
            latitude -= 180;

            if (latitude > 90)
            {
                latitude = 180 - latitude;
                longitude += 180;
            }
            else if (latitude < -90)
            {
                latitude = -180 - latitude;
                longitude += 180;
            }

            longitude = ((longitude + 180)%360);
            if (longitude < 0) longitude += 360;
            longitude -= 180;

            _mLatitude = new Angle(latitude);
            _mLongitude = new Angle(longitude);
        }

        /// <summary>
        ///     Test whether or not another coordinate is close to this coordinate
        ///     within a defined precision.
        /// </summary>
        /// <param name="other">The coordinates of the ther place</param>
        /// <param name="precision">The precsion (optional, defaults to some small value)</param>
        /// <returns>True if the places are close to each other</returns>
        public bool IsApproximatelyEqual(
            GlobalCoordinates other,
            double precision = ExtendDouble.DefaultPrecision)
        {
            return _mLongitude.Degrees.IsApproximatelyEqual(other.Longitude.Degrees, precision)
                   && _mLatitude.Degrees.IsApproximatelyEqual(other.Latitude.Degrees, precision);
        }

        /// <summary>
        ///     Get a hash code for these coordinates.
        /// </summary>
        /// <returns>The hash code</returns>
        public override int GetHashCode()
        {
            unchecked
            {
                return (_mLongitude.GetHashCode() * 397) ^ _mLatitude.GetHashCode();
            }
        }

        /// <summary>
        ///     Compare these coordinates to other coordinates for equality
        /// </summary>
        /// <param name="other">The other coordinates to compare to</param>
        /// <returns>true if they are equal</returns>
        public bool Equals(GlobalCoordinates other)
        {
            return (_mLongitude == other._mLongitude) && (_mLatitude == other._mLatitude);
        }

        /// <summary>
        ///     Compare these coordinates to another object for equality.
        /// </summary>
        /// <param name="obj"></param>
        /// <returns>True if they are the same</returns>
        public override bool Equals(object obj)
        {
            if (!(obj is GlobalCoordinates)) return false;

            var other = (GlobalCoordinates) obj;

            return ((IEquatable<GlobalCoordinates>)this).Equals(other);
        }

        /// <summary>
        ///     Get coordinates as a culture invariant string.
        /// </summary>
        /// <returns>The coordinates as culture invariant string</returns>
        public override string ToString()
        {
            var builder = new StringBuilder();

            builder.Append(_mLatitude.Abs());
            builder.Append((_mLatitude >= Angle.Zero) ? 'N' : 'S');
            builder.Append(';');
            builder.Append(_mLongitude.Abs());
            builder.Append((_mLongitude >= Angle.Zero) ? 'E' : 'W');
            builder.Append(';');

            return builder.ToString();
        }


        #region operators

        /// <summary>
        ///     Test whether two GlobalCoordinates are the same
        /// </summary>
        /// <param name="lhs">The first coordinate</param>
        /// <param name="rhs">The second coordinate</param>
        /// <returns>True if they are the same</returns>
        public static bool operator ==(GlobalCoordinates lhs, GlobalCoordinates rhs)
        {
            return lhs.Equals(rhs);
        }

        /// <summary>
        ///     Test whether two GlobalCoordinates are not the same
        /// </summary>
        /// <param name="lhs">The first coordinate</param>
        /// <param name="rhs">The second coordinate</param>
        /// <returns>True if they are not the same</returns>
        public static bool operator !=(GlobalCoordinates lhs, GlobalCoordinates rhs)
        {
            return !lhs.Equals(rhs);
        }

        /// <summary>
        ///     Test whether one GlobalCoordinates is greater than the other
        /// </summary>
        /// <param name="lhs">The first coordinate</param>
        /// <param name="rhs">The second coordinate</param>
        /// <returns>True if the first coordinate is greater</returns>
        public static bool operator >(GlobalCoordinates lhs, GlobalCoordinates rhs)
        {
            return lhs.CompareTo(rhs) > 0;
        }

        /// <summary>
        ///     Test whether one GlobalCoordinates is greater or equal than the other
        /// </summary>
        /// <param name="lhs">The first coordinate</param>
        /// <param name="rhs">The second coordinate</param>
        /// <returns>True if the first coordinate is greater or equal</returns>
        public static bool operator >=(GlobalCoordinates lhs, GlobalCoordinates rhs)
        {
            return lhs.CompareTo(rhs) >= 0;
        }

        /// <summary>
        ///     Test whether one GlobalCoordinates is smaller than the other
        /// </summary>
        /// <param name="lhs">The first coordinate</param>
        /// <param name="rhs">The second coordinate</param>
        /// <returns>True if the first coordinate is smaller</returns>
        public static bool operator <(GlobalCoordinates lhs, GlobalCoordinates rhs)
        {
            return lhs.CompareTo(rhs) < 0;
        }

        /// <summary>
        ///     Test whether one GlobalCoordinates is smaller or equal than the other
        /// </summary>
        /// <param name="lhs">The first coordinate</param>
        /// <param name="rhs">The second coordinate</param>
        /// <returns>True if the first coordinate is smaller or equal</returns>
        public static bool operator <=(GlobalCoordinates lhs, GlobalCoordinates rhs)
        {
            return lhs.CompareTo(rhs) <= 0;
        }

        #endregion
    }
}