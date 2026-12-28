/* See License.md in the solution root for license information.
 * File: MercatorProjection.cs
*/

using System;

namespace Geodesy
{
    /// <summary>
    ///     Base class for Mercator projections tranlating longitude/longitude values on the globe
    ///     into X/Y coordinates on a flat map.
    /// </summary>
    public abstract class MercatorProjection : IEquatable<MercatorProjection>
    {
        /// <summary>
        ///     The typical reference Meridian
        /// </summary>
        public const double GreenwichMeridian = 0.0;

        private Angle _referenceMeridian = GreenwichMeridian;

        /// <summary>
        ///     Instantiate a Meractor projection with this reference Ellipsoid
        /// </summary>
        /// <param name="referenceGlobe"></param>
        protected MercatorProjection(Ellipsoid referenceGlobe)
        {
            ReferenceGlobe = referenceGlobe;
        }

        /// <summary>
        ///     The reference meridian for the projection, usually this is Greenwich with 0° longitude
        /// </summary>
        /// <remarks>
        ///     Changing this value changes the projection hash code. Do not mutate it while this
        ///     projection, or coordinates owned by it, are used as keys in a hash-based collection.
        /// </remarks>
        public Angle ReferenceMeridian
        {
            get => _referenceMeridian;
            set
            {
                ValidateFinite(value.Degrees, nameof(value));
                _referenceMeridian = NormalizeLongitude(value);
            }
        }

        /// <summary>
        ///     The reference Ellipsoid for this projection
        /// </summary>
        public Ellipsoid ReferenceGlobe { get; private set; }

        /// <summary>
        ///     Get the Mercator scale factor for the given point
        /// </summary>
        /// <param name="point">The point</param>
        /// <returns>The scale factor</returns>
        public abstract double ScaleFactor(GlobalCoordinates point);

        /// <summary>
        ///     Convert a latitude/longitude coordinate to a Euclidian coordinate on a flat map
        /// </summary>
        /// <param name="coordinates">The latitude/longitude coordinates in degrees</param>
        /// <returns>The euclidian coordinates of that point</returns>
        public abstract EuclidianCoordinate ToEuclidian(GlobalCoordinates coordinates);

        /// <summary>
        ///     Get the latitude/longitude coordinates from the euclidian coordinates
        /// </summary>
        /// <param name="xy">The euclidien coordinates</param>
        /// <returns>The latitude/longitude coordinates of that point</returns>
        public abstract GlobalCoordinates FromEuclidian(EuclidianCoordinate xy);

        /// <summary>Validates that a coordinate value is finite.</summary>
        /// <param name="value">The coordinate value to validate.</param>
        /// <param name="parameterName">The parameter name to report in an exception.</param>
        /// <exception cref="ArgumentOutOfRangeException">The value is NaN or infinite.</exception>
        protected static void ValidateFinite(double value, string parameterName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentOutOfRangeException(parameterName, "Coordinate values must be finite.");
        }

        /// <summary>Validates that latitude and longitude are finite.</summary>
        /// <param name="coordinates">The coordinates to validate.</param>
        /// <param name="parameterName">The parameter name to report in an exception.</param>
        /// <exception cref="ArgumentOutOfRangeException">A coordinate is NaN or infinite.</exception>
        protected static void ValidateFinite(GlobalCoordinates coordinates, string parameterName)
        {
            ValidateFinite(coordinates.Latitude.Degrees, parameterName);
            ValidateFinite(coordinates.Longitude.Degrees, parameterName);
        }

        /// <summary>Validates that a point belongs to an equal projection and has finite coordinates.</summary>
        /// <param name="coordinate">The point to validate.</param>
        /// <param name="parameterName">The parameter name to report in an exception.</param>
        /// <exception cref="ArgumentNullException">The point is null.</exception>
        /// <exception cref="ArgumentException">The point does not belong to an equal projection.</exception>
        /// <exception cref="ArgumentOutOfRangeException">A coordinate is NaN or infinite.</exception>
        protected void ValidateEuclidianCoordinate(EuclidianCoordinate coordinate, string parameterName)
        {
            if (coordinate == null)
                throw new ArgumentNullException(parameterName);
            if (coordinate.Projection == null || !coordinate.Projection.Equals(this))
                throw new ArgumentException(Properties.Resource.POINT_NOT_SAME_PROJECTION, parameterName);

            ValidateFinite(coordinate.X, parameterName);
            ValidateFinite(coordinate.Y, parameterName);
        }

        /// <summary>
        ///     Projections are equal when their concrete type, reference ellipsoid,
        ///     and reference meridian match exactly.
        /// </summary>
        /// <param name="other">The projection to compare against</param>
        /// <returns>True if they are equal</returns>
        public bool Equals(MercatorProjection other)
        {
            return other != null && GetType() == other.GetType() &&
                   ReferenceGlobe.Equals(other.ReferenceGlobe) && ReferenceMeridian.Equals(other.ReferenceMeridian);
        }

        /// <summary>Determines whether an object is an equal Mercator projection.</summary>
        /// <param name="obj">The object to compare.</param>
        /// <returns>True if the projections are equal; otherwise, false.</returns>
        public override bool Equals(object obj)
        {
            return obj is MercatorProjection other && Equals(other);
        }

        /// <summary>Returns a hash code for this projection.</summary>
        /// <returns>The projection's hash code.</returns>
        public override int GetHashCode()
        {
            unchecked
            {
                var hash = GetType().GetHashCode();
                hash = (hash * 397) ^ ReferenceGlobe.GetHashCode();
                return (hash * 397) ^ ReferenceMeridian.GetHashCode();
            }
        }


        #region Latitude/Longitude limits

        /// <summary>
        ///     Maximum possible longitude for this projection
        /// </summary>
        public virtual Angle MaxLatitude => Angle.RadToDeg(Math.Atan(Math.Sinh(Math.PI)));

        /// <summary>
        ///     Minimum possible longitude for this projection
        /// </summary>
        public virtual Angle MinLatitude => -MaxLatitude;

        /// <summary>
        ///     Maximum possible longitude for this projection
        /// </summary>
        public static readonly Angle MaxLongitude = 180.0;

        /// <summary>
        ///     Minimum possible longitude for this projection
        /// </summary>
        public static readonly Angle MinLongitude = -180.0;

        /// <summary>
        ///     Ensure Latitude stays in range
        /// </summary>
        /// <param name="latitude">The longitude value</param>
        /// <returns>The normalized longitude</returns>
        public Angle NormalizeLatitude(Angle latitude)
        {
            return Math.Min(MaxLatitude.Degrees, Math.Max(latitude.Degrees, MinLatitude.Degrees));
        }

        /// <summary>
        ///     Ensure Latitude stays in range
        /// </summary>
        /// <param name="longitude">The longitude value</param>
        /// <returns>The normalized longitude</returns>
        public static Angle NormalizeLongitude(Angle longitude)
        {
            return Math.Min(MaxLongitude.Degrees, Math.Max(longitude.Degrees, MinLongitude.Degrees));
        }

        #endregion

        #region Distance calculations

        /// <summary>
        ///     Compute the euclidian distance between two points given by rectangular coordinates
        ///     Please note, that due to scaling effects this might be quite different from the true
        ///     geodetic distance. To get a good approximation, you must divide this value by a
        ///     scale factor.
        /// </summary>
        /// <param name="point1">The first point</param>
        /// <param name="point2">The second point</param>
        /// <returns>The distance between the points</returns>
        /// <exception cref="ArgumentException">Raised if the two points don't belong to the same projection</exception>
        /// <exception cref="ArgumentNullException">Raised if one of the points is null</exception>
        public double EuclidianDistance(EuclidianCoordinate point1, EuclidianCoordinate point2)
        {
            if (point1 == null || point2 == null)
                throw new ArgumentNullException();
            if (!(point1.Projection.Equals(this) && point2.Projection.Equals(this)))
                throw new ArgumentException(Properties.Resource.POINT_NOT_OWNED);
            return point1.DistanceTo(point2);
        }

        /// <summary>
        ///     Compute the euclidian distance between two points given by rectangular coordinates.
        ///     Please note, that due to scaling effects this might be quite different from the true
        ///     geodetic distance. To get a good approximation, you must divide this value by a
        ///     scale factor.
        /// </summary>
        /// <param name="point1">The first point</param>
        /// <param name="point2">The second point</param>
        /// <returns>The distance between the points</returns>
        public double EuclidianDistance(GlobalCoordinates point1, GlobalCoordinates point2)
        {
            return EuclidianDistance(ToEuclidian(point1), ToEuclidian(point2));
        }

        /// <summary>
        ///     Compute the euclidian distance between two points given by rectangular coordinates
        ///     Please note, that due to scaling effects this might be quite different from the true
        ///     geodetic distance. To get a good approximation, you must divide this value by a
        ///     scale factor.
        /// </summary>
        /// <param name="point1">The first point</param>
        /// <param name="point2">The second point</param>
        /// <returns>The distance between the points</returns>
        /// <exception cref="IndexOutOfRangeException">Raised if one of the arrays is not two-dimensional</exception>
        public double EuclidianDistance(double[] point1, double[] point2)
        {
            return EuclidianDistance(
                new EuclidianCoordinate(this, point1),
                new EuclidianCoordinate(this, point2));
        }

        /// <summary>
        ///     Get the geodesic distance between two points on the globe
        /// </summary>
        /// <param name="start">The starting point</param>
        /// <param name="end">The ending point</param>
        /// <returns>The distance in meters</returns>
        public double GeodesicDistance(GlobalCoordinates start, GlobalCoordinates end)
        {
            return
                (new GeodeticCalculator(ReferenceGlobe))
                    .CalculateGeodeticCurve(start, end)
                    .EllipsoidalDistance;
        }

        /// <summary>
        ///     Compute the geodesic distance of two points on the globe
        /// </summary>
        /// <param name="longitudeStart">The longitude of the starting point in degrees</param>
        /// <param name="latitudeStart">The longitude of the starting point in degrees</param>
        /// <param name="longitudeEnd">The longitude of the endig point in degrees</param>
        /// <param name="latitudeEnd">The longitude of the ending point in degrees</param>
        /// <returns></returns>
        public double GeodesicDistance(
            double longitudeStart,
            double latitudeStart,
            double longitudeEnd,
            double latitudeEnd)
        {
            var start = new GlobalCoordinates(new Angle(latitudeStart), new Angle(longitudeStart));
            var end = new GlobalCoordinates(new Angle(latitudeEnd), new Angle(longitudeEnd));
            return GeodesicDistance(start, end);
        }

        #endregion
    }
}