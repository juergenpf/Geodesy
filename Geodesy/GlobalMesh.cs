/* See License.md in the solution root for license information.
 * File: GlobalMesh.cs
*/

using System;
using System.Collections.Generic;

namespace Geodesy
{
    /// <summary>
    ///     This class overlays the globe with a mesh of squares.
    ///     The algorithm is based on subdividing the UTM grids into
    ///     finer cell structures, so the coverage is for latitudes
    ///     between 80° South and 84° North.
    /// </summary>
    public class GlobalMesh
    {
        private const int MinimumMeshSize = 1;

        // The maximum number of cells required for any UTM Grid 

        // The maximum vertical number of cells in any UTM Grid
        private readonly long _maxVerticalMeshes;

        /// <summary>
        ///     Instantiate the Mesh with the given nuber of meters as the size
        ///     of the mesh squares. We do not support squares less than 1m.
        ///     Please note that the actual mesh size used is a derived value
        ///     that approximates the requested mesh size in order to provide
        ///     better computational efficiency.
        /// </summary>
        /// <param name="meshSizeinMeters">The size of the squares in meter. The defauklt value is 1000m.</param>
        /// <exception cref="ArgumentOutOfRangeException">Raised if an invalid mesh size is specified</exception>
        public GlobalMesh(int meshSizeinMeters = 1000)
        {
            if (meshSizeinMeters < MinimumMeshSize)
                throw new ArgumentOutOfRangeException(Properties.Resource.MESHSIZE_MIN_VIOLATION);
            
            MeshSize = meshSizeinMeters;
            var dblSquareSize = (double) meshSizeinMeters;
            var maxWidth = double.MinValue;
            var maxHeight = double.MinValue;

            for (var ord = 0; ord < UtmGrid.NumberOfGrids; ord++)
            {
                if (!UtmGrid.IsValidOrdinal(ord)) continue;
                var theGrid = new UtmGrid(Projection, ord);
                maxWidth = Math.Max(maxWidth, theGrid.MapWidth);
                maxHeight = Math.Max(maxHeight, theGrid.MapHeight);
            }

            var maxHorizontalMeshes =
                (long) Math.Round((maxWidth + dblSquareSize - 1.0)/dblSquareSize, MidpointRounding.AwayFromZero);
            _maxVerticalMeshes =
                (long) Math.Round((maxHeight + dblSquareSize - 1.0)/dblSquareSize, MidpointRounding.AwayFromZero);
            if (maxHorizontalMeshes < 2 || _maxVerticalMeshes < 2)
                throw new ArgumentOutOfRangeException(Properties.Resource.MESHSIZE_TOO_BIG);
            Count = maxHorizontalMeshes*_maxVerticalMeshes;
        }

        /// <summary>
        ///     The size of the mesh squares in meters. We only support full meters.
        /// </summary>
        public int MeshSize { get; private set; }

        /// <summary>
        ///     The UTM Projection for the Globe we cover with the mesh.
        /// </summary>
        public UtmProjection Projection { get; } = new UtmProjection();

        /// <summary>
        ///     The (maximum) total number of meshes used to cover an UTM Grid.
        ///     Individual Grids may actually be covered by fewer mesh-cells.
        /// </summary>
        public long Count { get; }

        /// <summary>
        ///     The maximum number of a mesh
        /// </summary>
        public long GlobalCount => Count*UtmGrid.NumberOfUsedGrids;

        private static int OrdinalFromGridIndex(int gridIndex)
        {
            for (var ordinal = 0; ordinal < UtmGrid.NumberOfGrids; ordinal++)
            {
                if (!UtmGrid.IsValidOrdinal(ordinal)) continue;
                if (gridIndex-- == 0) return ordinal;
            }

            throw new ArgumentOutOfRangeException(nameof(gridIndex));
        }

        private static int GridIndexFromOrdinal(int ordinal)
        {
            var gridIndex = 0;
            for (var candidate = 0; candidate < UtmGrid.NumberOfGrids; candidate++)
            {
                if (!UtmGrid.IsValidOrdinal(candidate)) continue;
                if (candidate == ordinal) return gridIndex;
                gridIndex++;
            }

            throw new ArgumentOutOfRangeException(nameof(ordinal));
        }

        /// <summary>
        ///     Return the UtmGrid this mesh belongs to
        /// </summary>
        /// <param name="meshNumber"></param>
        /// <returns>The UtmGrid in which this mesh cell is located</returns>
        /// <exception cref="ArgumentOutOfRangeException">Raised if an invalid mesh number is specified</exception>
        public UtmGrid Grid(long meshNumber)
        {
            ValidateMeshNumber(meshNumber);
            var gridIndex = (int)(meshNumber / Count);
            return new UtmGrid(Projection, OrdinalFromGridIndex(gridIndex));
        }

        /// <summary>
        ///     Get the globally unique Mesh number of a coordinate
        /// </summary>
        /// <param name="coord">The UTM coordinate to convert</param>
        /// <returns>The mesh number to which the coordinate belongs</returns>
        public long MeshNumber(UtmCoordinate coord)
        {
            var relX = (long) Math.Round(coord.X - coord.Grid.SouthernWest.X, MidpointRounding.AwayFromZero)/MeshSize;
            if (relX < 0)
                throw new GeodesyException(Properties.Resource.INTERNAL_INCONSISTENCY); 
            var relY = (long) Math.Round(coord.Y - coord.Grid.SouthernWest.Y, MidpointRounding.AwayFromZero)/MeshSize;
            if (relY < 0)
                throw new GeodesyException(Properties.Resource.INTERNAL_INCONSISTENCY);
            var gridIndex = GridIndexFromOrdinal(coord.Grid.Ordinal);
            var res = gridIndex*Count + relX*_maxVerticalMeshes + relY;
            return res;
        }

        /// <summary>
        ///     Get the globally unique Mesh number of a location given by
        ///     latitude and longitude.
        /// </summary>
        /// <param name="coord">The location to convert</param>
        /// <returns>The mesh number to which the location belongs</returns>
        public long MeshNumber(GlobalCoordinates coord)
        {
            return MeshNumber((UtmCoordinate) Projection.ToEuclidian(coord));
        }

        /// <summary>
        ///     Get the globally unique Mesh number of a location given by
        ///     latitude and longitude.
        /// </summary>
        /// <param name="latitude">The latitude (in degrees)</param>
        /// <param name="longitude">The longitude (in degrees)</param>
        /// <returns>The mesh number to which the location belongs</returns>
        public long MeshNumber(Angle latitude, Angle longitude)
        {
            return MeshNumber(new GlobalCoordinates(latitude, longitude));
        }

        private void ValidateMeshNumber(long meshNumber)
        {
            if (meshNumber < 0 || meshNumber >= GlobalCount)
                throw new ArgumentOutOfRangeException(Properties.Resource.INVALID_MESH_NUMBER);
        }

        private void MeshOrigin(long meshNumber, out long relX, out long relY)
        {
            var local = meshNumber%(Count);
            relX = (local/_maxVerticalMeshes)*MeshSize;
            relY = (local%_maxVerticalMeshes)*MeshSize;
        }

        /// <summary>
        ///     Return the central coordinates of a Mesh given by its number.
        ///     Please note that this center is on the UTM map, but at the borders
        ///     of a grid this coordinate may actually overlap and belong to another
        ///     UTM grid. So if you convert them to a Latitude/Longitude and then back
        ///     to an UtmCoordinate, you may get different values.
        /// </summary>
        /// <param name="meshNumber">The number of the mesh</param>
        /// <returns>The UTM coordinates of the center of the square</returns>
        /// <exception cref="ArgumentOutOfRangeException">Raised if an invalid mesh number is specified</exception>
        public UtmCoordinate CenterOf(long meshNumber)
        {
            var theGrid = Grid(meshNumber);
            MeshOrigin(meshNumber, out long relX, out long relY);
            var nx = (double)relX + 0.5*(double)MeshSize;
            var ny = (double)relY + 0.5*(double)MeshSize;
            return new UtmCoordinate(theGrid, theGrid.SouthernWest.X + nx, theGrid.SouthernWest.Y + ny);
        }

        /// <summary>
        ///     Return the lower left corner coordinates of a Mesh given by its number.
        ///     Please note that this point is on the UTM map, but at the borders
        ///     of a grid this coordinate may actually overlap and belong to another
        ///     UTM grid. So if you convert them to a Latitude/Longitude and then back
        ///     to an UtmCoordinate, you may get different values.
        /// </summary>
        /// <param name="meshNumber"></param>
        /// <returns>The UTM coordinates of the lower left corner of the Mesh</returns>
        /// <exception cref="ArgumentOutOfRangeException">Raised if an invalid mesh number is specified</exception>
        public UtmCoordinate LowerLeft(long meshNumber)
        {
            var theGrid = Grid(meshNumber);
            MeshOrigin(meshNumber, out long relX, out long relY);
            return new UtmCoordinate(theGrid, theGrid.SouthernWest.X + relX, theGrid.SouthernWest.Y + relY);
        }

        /// <summary>
        ///     Return the lower right corner coordinates of a Mesh given by its number.
        ///     Please note that this point is on the UTM map, but at the borders
        ///     of a grid this coordinate may actually overlap and belong to another
        ///     UTM grid. So if you convert them to a Latitude/Longitude and then back
        ///     to an UtmCoordinate, you may get different values.
        /// </summary>
        /// <param name="meshNumber"></param>
        /// <returns>The UTM coordinates of the lower right corner of the Mesh</returns>
        /// <exception cref="ArgumentOutOfRangeException">Raised if an invalid mesh number is specified</exception>
        public UtmCoordinate LowerRight(long meshNumber)
        {
            var theGrid = Grid(meshNumber);
            MeshOrigin(meshNumber, out long relX, out long relY);
            relX += MeshSize;
            return new UtmCoordinate(theGrid, theGrid.SouthernWest.X + relX, theGrid.SouthernWest.Y + relY);
        }

        /// <summary>
        ///     Return the upper left corner coordinates of a Mesh given by its number.
        ///     Please note that this point is on the UTM map, but at the borders
        ///     of a grid this coordinate may actually overlap and belong to another
        ///     UTM grid. So if you convert them to a Latitude/Longitude and then back
        ///     to an UtmCoordinate, you may get different values.
        /// </summary>
        /// <param name="meshNumber"></param>
        /// <returns>The UTM coordinates of the upper left corner of the Mesh</returns>
        /// <exception cref="ArgumentOutOfRangeException">Raised if an invalid mesh number is specified</exception>
        public UtmCoordinate UpperLeft(long meshNumber)
        {
            var theGrid = Grid(meshNumber);
            MeshOrigin(meshNumber, out long relX, out long relY);
            relY += MeshSize;
            return new UtmCoordinate(theGrid, theGrid.SouthernWest.X + relX, theGrid.SouthernWest.Y + relY);
        }

        /// <summary>
        ///     Return the upper right corner coordinates of a Mesh given by its number.
        ///     Please note that this point is on the UTM map, but at the borders
        ///     of a grid this coordinate may actually overlap and belong to another
        ///     UTM grid. So if you convert them to a Latitude/Longitude and then back
        ///     to an UtmCoordinate, you may get different values.
        /// </summary>
        /// <param name="meshNumber"></param>
        /// <returns>The UTM coordinates of the upper right corner of the Mesh</returns>
        /// <exception cref="ArgumentOutOfRangeException">Raised if an invalid mesh number is specified</exception>
        public UtmCoordinate UpperRight(long meshNumber)
        {
            var theGrid = Grid(meshNumber);
            MeshOrigin(meshNumber, out long relX, out long relY);
            relX += MeshSize;
            relY += MeshSize;
            return new UtmCoordinate(theGrid, theGrid.SouthernWest.X + relX, theGrid.SouthernWest.Y + relY);
        }

        /// <summary>
        ///     Get the list of neighbor meshes in a specified "distance". Distance 1 means
        ///     direct neighbors, 2 means neighbors that are 2 meshes away etc.
        /// </summary>
        /// <param name="meshNumber">The mesh number</param>
        /// <param name="distance">The distance (0-3 currently supported)</param>
        /// <returns>The list of mesh numbers of the neighbors</returns>
        /// <exception cref="ArgumentOutOfRangeException">Raised if an invalid mesh number is specified</exception>
        public List<long> Neighborhood(long meshNumber, int distance)
        {
            const int maxDistance = 3;

            if (distance < 0 || distance > maxDistance)
                throw new ArgumentOutOfRangeException(Properties.Resource.INVALID_DISTANCE);

            if (distance == 0)
            {
                return new List<long> {meshNumber};
            }

            var center = Projection.FromEuclidian(CenterOf(meshNumber));
            var calc = new GeodeticCalculator(Projection.ReferenceGlobe);
            var result = new List<long>();

            for (var y = -distance; y <= distance; y++)
            {
                var bearing = Math.Sign(y) < 0 ? 180.0 : 0.0;
                var vertical = (y != 0) ? 
                    calc.CalculateEndingGlobalCoordinates(center, bearing, (double)(Math.Abs(y) * MeshSize)) 
                    : center;
                for (var x = -distance; x <= distance; x++)
                {
                    if ((x != 0 || y != 0)) {
                        var add = false;
                        if (Math.Abs(y) == distance)
                        {
                            add = true;
                        }
                        else
                        {
                            if (Math.Abs(x) == distance)
                                add = true;
                        }

                        if (!add) continue;
                        bearing = Math.Sign(x) < 0 ? 270.0 : 90.0;
                        var horizontal = (x != 0) ? 
                            calc.CalculateEndingGlobalCoordinates(vertical, bearing, (double)(Math.Abs(x) * MeshSize)) 
                            : vertical;
                        try
                        {
                            result.Add(MeshNumber(horizontal));
                        }
                        catch (Exception) { }
                    }
                }
            }
            return result;
        }
    }
}