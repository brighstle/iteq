using System.Threading.Tasks;
using ITEQ.Wms.Infrastructure.Services;

namespace ITEQ.Wms.Tests
{
    /// <summary>
    /// Stub that bypasses raw SQL so InMemory DB tests work.
    /// Used by StockCountTests, ReturnsWorkflowTests, and other tests that need document sequence generation.
    /// </summary>
    internal class FakeDocSeqService : DocumentSequenceService
    {
        private int _counter;

        public FakeDocSeqService() : base(null!) { }

        public override Task<string> NextAsync(string code)
            => Task.FromResult($"{code}-{++_counter:D8}");
    }
}
