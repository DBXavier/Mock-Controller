using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using mock.depart.Data;
using mock.depart.Models;
using mock.depart.Services;
using System.Collections.Generic;
using System.Linq;

namespace mock.depart.Tests
{
    [TestClass]
    public class CatsServiceTests
    {
        private Mock<ApplicationDbContext> _mockContext = null!;
        private Mock<DbSet<Cat>> _mockSet = null!;
        private CatsService _service = null!;
        private List<Cat> _catData = null!;

        [TestInitialize]
        public void Setup()
        {
            // Sample in-memory list backing the mocked DbSet
            _catData = new List<Cat>
            {
                new Cat { Id = 1, Name = "Whiskers" },
                new Cat { Id = 2, Name = "Mittens" }
            };

            var queryable = _catData.AsQueryable();

            _mockSet = new Mock<DbSet<Cat>>();

            // Configure IQueryable behavior for GetAll()
            _mockSet.As<IQueryable<Cat>>().Setup(m => m.Provider).Returns(queryable.Provider);
            _mockSet.As<IQueryable<Cat>>().Setup(m => m.Expression).Returns(queryable.Expression);
            _mockSet.As<IQueryable<Cat>>().Setup(m => m.ElementType).Returns(queryable.ElementType);
            _mockSet.As<IQueryable<Cat>>().Setup(m => m.GetEnumerator()).Returns(() => queryable.GetEnumerator());

            // Configure Find(id) for Get(id), Exists(id), and Delete(id)
            _mockSet.Setup(m => m.Find(It.IsAny<object[]>()))
                    .Returns<object[]>(ids => _catData.FirstOrDefault(c => c.Id == (int)ids[0]));

            // Configure Remove(item) for Delete(id)
            _mockSet.Setup(m => m.Remove(It.IsAny<Cat>()))
                    .Callback<Cat>(c => _catData.Remove(c));

            // Configure ApplicationDbContext
            var options = new DbContextOptionsBuilder<ApplicationDbContext>().Options;
            _mockContext = new Mock<ApplicationDbContext>(options);
            _mockContext.Setup(c => c.Set<Cat>()).Returns(_mockSet.Object);

            _service = new CatsService(_mockContext.Object);
        }

        // 1. Cover parameterless constructors in CatsService & BaseService
        [TestMethod]
        public void ParameterlessConstructor_ShouldInstantiate()
        {
            var emptyService = new CatsService();
            Assert.IsNotNull(emptyService);
        }

        // 2. Cover Add()
        [TestMethod]
        public void Add_ValidCat_CallsDbAddAndSaveChanges()
        {
            var newCat = new Cat { Id = 3, Name = "Garfield" };

            var result = _service.Add(newCat);

            Assert.AreEqual(newCat, result);
            _mockContext.Verify(db => db.Add(newCat), Times.Once);
            _mockContext.Verify(db => db.SaveChanges(), Times.Once);
        }

        // 3. Cover Update()
        [TestMethod]
        public void Update_ValidCat_CallsDbUpdateAndSaveChanges()
        {
            var existingCat = _catData[0];
            existingCat.Name = "Updated Name";

            var result = _service.Update(existingCat);

            Assert.AreEqual("Updated Name", result.Name);
            _mockContext.Verify(db => db.Update(existingCat), Times.Once);
            _mockContext.Verify(db => db.SaveChanges(), Times.Once);
        }

        // 4. Cover Delete() - Branch 1: Item EXISTS (item != null)
        [TestMethod]
        public void Delete_ExistingId_RemovesItemAndSaves()
        {
            var result = _service.Delete(1);

            Assert.IsNotNull(result);
            Assert.AreEqual(1, result.Id);
            _mockSet.Verify(s => s.Remove(It.Is<Cat>(c => c.Id == 1)), Times.Once);
            _mockContext.Verify(db => db.SaveChanges(), Times.Once);
        }

        // 5. Cover Delete() - Branch 2: Item DOES NOT EXIST (item == null)
        [TestMethod]
        public void Delete_NonExistingId_DoesNotRemoveButSaves()
        {
            var result = _service.Delete(999);

            Assert.IsNull(result);
            _mockSet.Verify(s => s.Remove(It.IsAny<Cat>()), Times.Never);
            _mockContext.Verify(db => db.SaveChanges(), Times.Once);
        }

        // 6. Cover GetAll()
        [TestMethod]
        public void GetAll_ReturnsAllCats()
        {
            var result = _service.GetAll().ToList();

            Assert.AreEqual(2, result.Count);
        }

        // 7. Cover Get(id) - Found & Not Found
        [TestMethod]
        public void Get_ExistingAndNonExistingId_ReturnsExpected()
        {
            var found = _service.Get(1);
            var notFound = _service.Get(999);

            Assert.IsNotNull(found);
            Assert.AreEqual(1, found.Id);
            Assert.IsNull(notFound);
        }

        // 8. Cover Exists(id) - Both true and false branches
        [TestMethod]
        public void Exists_ValidAndInvalidId_ReturnsTrueAndFalse()
        {
            Assert.IsTrue(_service.Exists(1));
            Assert.IsFalse(_service.Exists(999));
        }

        // 9. Cover ChiffreChanceux()
        [TestMethod]
        public void ChiffreChanceux_ReturnsNumberBetween1And100()
        {
            int number = _service.ChiffreChanceux();

            Assert.IsTrue(number >= 1 && number <= 100);
        }
    }
}