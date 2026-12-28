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

This library is published through the public NuGet feed. Releases use NuGet.org Trusted Publishing so
no long-lived API key needs to be stored in GitHub. Configure a trusted publishing policy on NuGet.org
under the NuGet account or organization that owns the package, using GitHub repository owner
`juergenpf`, repository `Geodesy`, and workflow file `publish-nuget.yml` (leave the environment empty).
Add the NuGet.org profile name as the GitHub Actions repository variable
`NUGET_USER`. Then push a version tag matching the package version (for example, `v5.0.0`). The workflow
runs the tests and publishes only when the tag matches `Geodesy.csproj`.
