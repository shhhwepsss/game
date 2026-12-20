# .NET tests on pull requests

Run portable tests on pull requests without opening Unity or using its license. Compile the same simulation sources and NUnit test files that Unity uses. Use standard .NET vectors, quaternions and numbers in simulation, and convert at the Unity boundary. Keep Unity scenario tests and the local Unity selector.

Use the existing changed-path map, intersect the selected modules with the portable categories, and issue one `dotnet test` call with a category filter when appropriate. A complete portable selection runs the .NET test project without a filter. A selection with no portable categories stops after checking the selector. Changes to the portable project or its PR workflow run the complete portable suite.

Unity EditMode and PlayMode CI tests remain available through a separate manual workflow. That workflow may run both modes or one mode and requires a Unity license.
