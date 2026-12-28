This is a C# class library containing some very basic geodesic algorithms.
It is based on work by Mike Gavaghan 

(see http://www.gavaghan.org/blog/free-source-code/geodesy-library-vincentys-formula/)

and has been enhanced by me to cover also some variants of Mercators projection of the earth to
flat maps. I cover Spherical and Elliptical Mercator projections, mapping the earth to a single
flat map. I also handle the Universal Transverse Mercator (UTM) projection, dividing the earth into
smaller grids which are then each mapped to a flat map.
Finally - based on UTM - I implement an algorithm to put a finer grain mesh over the mapped area of
 the earth to be able to classify a geo-location by a discrete globally unique mesh number. This
 is done in order to facilitacte the application of some discrete algorithms - especially in the
 area of machine learning - on geo locations.

This library is published through the public NuGet feed. To publish a release, configure a repository
secret named `NUGET_API_KEY` with a NuGet.org API key that has package-push permissions, then push a
version tag matching the package version (for example, `v5.0.0`). GitHub Actions runs the tests and
publishes the package when the tag matches `Geodesy.csproj`.
