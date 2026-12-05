// The app keeps its state in static stores (AppStorage, AppPolicy cache), so tests must not run in parallel.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
