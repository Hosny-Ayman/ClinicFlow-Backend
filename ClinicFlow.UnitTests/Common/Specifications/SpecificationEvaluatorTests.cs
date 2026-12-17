using System.Linq.Expressions;
using ClinicFlow.Application.Common.Specifications;
using Xunit;

namespace ClinicFlow.UnitTests.Common.Specifications
{
    public class SpecificationEvaluatorTests
    {
        private class TestEntity
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public bool IsActive { get; set; }
        }

        private class TestSpecification : BaseSpecification<TestEntity>
        {
            public void WithCriteria(Expression<Func<TestEntity, bool>> criteria) => AddCriteria(criteria);
            public void WithOrderBy(Expression<Func<TestEntity, object>> orderBy) => AddOrderBy(orderBy);
            public void WithOrderByDescending(Expression<Func<TestEntity, object>> orderByDesc) => AddOrderByDescending(orderByDesc);
        }

        #region GET QUERY TESTS

        [Fact]
        public void GetQuery_WithMultipleCriteria_ShouldApplyAllFilters()
        {
            // Arrange
            var data = new List<TestEntity>
            {
                new() { Id = 1, Name = "Alpha", IsActive = true },
                new() { Id = 2, Name = "Beta", IsActive = false },
                new() { Id = 3, Name = "AlphaTwo", IsActive = true }
            }.AsQueryable();

            var spec = new TestSpecification();
            spec.WithCriteria(x => x.IsActive);
            spec.WithCriteria(x => x.Name.StartsWith("Alpha"));

            // Act
            var result = SpecificationEvaluator.GetQuery(data, spec).ToList();

            // Assert
            Assert.Equal(2, result.Count);
            Assert.Equal(new[] { 1, 3 }, result.Select(r => r.Id));
        }

        [Fact]
        public void GetQuery_WithOrderBy_ShouldSortAscending()
        {
            // Arrange
            var data = new List<TestEntity>
            {
                new() { Id = 3, Name = "C" },
                new() { Id = 1, Name = "A" },
                new() { Id = 2, Name = "B" }
            }.AsQueryable();

            var spec = new TestSpecification();
            spec.WithOrderBy(x => x.Id);

            // Act
            var result = SpecificationEvaluator.GetQuery(data, spec).ToList();

            // Assert
            Assert.Equal(new[] { 1, 2, 3 }, result.Select(r => r.Id));
        }

        [Fact]
        public void GetQuery_WithOrderByDescending_ShouldSortDescending()
        {
            // Arrange
            var data = new List<TestEntity>
            {
                new() { Id = 1, Name = "A" },
                new() { Id = 3, Name = "C" },
                new() { Id = 2, Name = "B" }
            }.AsQueryable();

            var spec = new TestSpecification();
            spec.WithOrderByDescending(x => x.Id);

            // Act
            var result = SpecificationEvaluator.GetQuery(data, spec).ToList();

            // Assert
            Assert.Equal(new[] { 3, 2, 1 }, result.Select(r => r.Id));
        }

        [Fact]
        public void GetQuery_WithEmptySpecification_ShouldReturnAllInOriginalOrder()
        {
            // Arrange
            var data = new List<TestEntity>
            {
                new() { Id = 2 },
                new() { Id = 1 }
            }.AsQueryable();

            var spec = new TestSpecification();

            // Act
            var result = SpecificationEvaluator.GetQuery(data, spec).ToList();

            // Assert
            Assert.Equal(new[] { 2, 1 }, result.Select(r => r.Id));
        }

        #endregion
    }
}
