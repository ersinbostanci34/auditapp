using System;
using System.Collections.Generic;
using System.IO;
using AuditApp.Api.Services;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AuditApp.Tests
{
    public class QuestionCatalogServiceTests
    {
        [Fact]
        public void LoadQuestionsFromWorkbook_ReturnsQuestions()
        {
            var dir = Directory.GetCurrentDirectory();
            while (!File.Exists(Path.Combine(dir, "AuditApp.sln")))
            {
                var parent = Directory.GetParent(dir);
                if (parent == null) break;
                dir = parent.FullName;
            }

            var workbook = Path.Combine(dir, "PHS_GID_F01_T03_P05.04_MarkaStandartlariKontrolListesi_962026.xlsx");
            Assert.True(File.Exists(workbook), $"Workbook not found at {workbook}");

            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string> { { "QuestionWorkbookPath", workbook } })
                .Build();

            var svc = new QuestionCatalogService(config);
            var qs = svc.GetAllQuestions();

            Assert.NotNull(qs);
            Assert.True(qs.Count > 0, "No questions loaded from workbook.");
        }
    }
}
