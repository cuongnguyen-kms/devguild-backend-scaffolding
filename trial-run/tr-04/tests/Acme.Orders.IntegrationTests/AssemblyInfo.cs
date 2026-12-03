// Serilog sets one static logger per host, so test classes that capture log events run one after another.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
