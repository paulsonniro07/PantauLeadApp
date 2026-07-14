using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Domain.Entities;
using PantauLead.Domain.Enums;
using PantauLead.Infrastructure.Persistence;
using PantauLead.Infrastructure.Rag;

namespace PantauLead.Infrastructure.Data;

/// <summary>
/// Seeds demo data on application startup when SEED_DATA=true.
/// Idempotent — skips if data already exists (checked by Source name).
/// Runs synchronously during startup, including embedding generation.
/// </summary>
public static class DataSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider, ILogger logger)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var embeddingService = scope.ServiceProvider.GetRequiredService<IEmbeddingService>();
        var chunkingService = scope.ServiceProvider.GetRequiredService<IChunkingService>();

        // Check if already seeded (check chunks, not sources — sources may exist from partial run)
        if (await dbContext.LeadDocumentChunks.AnyAsync())
        {
            logger.LogInformation("Data already seeded, skipping");
            return;
        }

        // If sources/leads exist but no chunks, clean them for fresh seed
        if (await dbContext.Leads.AnyAsync())
        {
            logger.LogWarning("Partial data found (leads without chunks). Cleaning for re-seed...");
            dbContext.LeadDocumentChunks.RemoveRange(dbContext.LeadDocumentChunks);
            dbContext.LeadNotes.RemoveRange(dbContext.LeadNotes);
            dbContext.Deals.RemoveRange(dbContext.Deals);
            dbContext.Leads.RemoveRange(dbContext.Leads);
            dbContext.Clicks.RemoveRange(dbContext.Clicks);
            dbContext.TrackedLinks.RemoveRange(dbContext.TrackedLinks);
            dbContext.Campaigns.RemoveRange(dbContext.Campaigns);
            dbContext.Sources.RemoveRange(dbContext.Sources);
            await dbContext.SaveChangesAsync();
        }

        logger.LogInformation("Seeding demo data...");

        // ── Sources ──────────────────────────────────────────────
        var facebook = new Source { Name = "Facebook" };
        var googleAds = new Source { Name = "Google Ads" };
        dbContext.Sources.AddRange(facebook, googleAds);
        await dbContext.SaveChangesAsync();

        // ── Campaigns ────────────────────────────────────────────
        var summerCampaign = new Campaign
        {
            Name = "Summer Sale 2026",
            SourceId = facebook.Id,
            UtmCampaignTag = "summer_sale_2026"
        };
        var googleCampaign = new Campaign
        {
            Name = "Google Search - Avanza",
            SourceId = googleAds.Id,
            UtmCampaignTag = "google_avanza_2026"
        };
        dbContext.Campaigns.AddRange(summerCampaign, googleCampaign);

        // ── Tracked Links ────────────────────────────────────────
        var link1 = new TrackedLink
        {
            CampaignId = summerCampaign.Id,
            SalesRepId = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Slug = "demo-link-1"
        };
        var link2 = new TrackedLink
        {
            CampaignId = googleCampaign.Id,
            SalesRepId = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Slug = "demo-link-2"
        };
        dbContext.TrackedLinks.AddRange(link1, link2);

        // ── Clicks ───────────────────────────────────────────────
        var click1 = new Click
        {
            TrackedLinkId = link1.Id,
            IpHash = "DEMO_CLICK_1",
            UserAgent = "Seed Demo",
            Timestamp = DateTime.UtcNow.AddDays(-3)
        };
        var click2 = new Click
        {
            TrackedLinkId = link2.Id,
            IpHash = "DEMO_CLICK_2",
            UserAgent = "Seed Demo",
            Timestamp = DateTime.UtcNow.AddDays(-2)
        };
        dbContext.Clicks.AddRange(click1, click2);
        await dbContext.SaveChangesAsync();

        // ── Leads ────────────────────────────────────────────────
        var leads = new List<Lead>
        {
            new()
            {
                Name = "Budi Santoso",
                Phone = "+6281111111111",
                CarInterest = "Toyota Avanza",
                FirstTouchClickId = click1.Id,
                Stage = LeadStage.New
            },
            new()
            {
                Name = "John Smith",
                Phone = "+6282222222222",
                CarInterest = "Honda Civic",
                FirstTouchClickId = click2.Id,
                Stage = LeadStage.Contacted
            },
            new()
            {
                Name = "Siti Rahayu",
                Phone = "+6283333333333",
                CarInterest = "Mitsubishi Pajero",
                FirstTouchClickId = click1.Id,
                Stage = LeadStage.TestDrive
            },
            new()
            {
                Name = "Michael Chen",
                Phone = "+6284444444444",
                CarInterest = "Toyota Fortuner",
                FirstTouchClickId = click2.Id,
                Stage = LeadStage.Negotiation
            },
            new()
            {
                Name = "Dewi Lestari",
                Phone = "+6285555555555",
                CarInterest = "Honda Brio",
                FirstTouchClickId = click1.Id,
                Stage = LeadStage.Won
            }
        };
        dbContext.Leads.AddRange(leads);
        await dbContext.SaveChangesAsync();

        // ── Deals ────────────────────────────────────────────────
        dbContext.Deals.Add(new Deal
        {
            LeadId = leads[4].Id, // Dewi — Won
            SalePrice = 185000000,
            Margin = 18500000,
            ClosedAt = DateTime.UtcNow.AddDays(-1),
            Status = DealStatus.Active
        });
        await dbContext.SaveChangesAsync();

        // ── Lead Notes (bilingual) ───────────────────────────────
        var notes = new List<LeadNote>
        {
            new()
            {
                LeadId = leads[0].Id, // Budi
                SourceType = NoteSourceType.WhatsAppMessage,
                Content = "Halo Pak Budi, terima kasih sudah menghubungi kami. Untuk Toyota Avanza tipe G 1.5 AT warna putih, saat ini stok ready ya Pak. Harga OTR Jakarta Rp 250.000.000. Untuk test drive bisa kami jadwalkan hari Sabtu jam 10 pagi.",
                Language = NoteLanguage.Id
            },
            new()
            {
                LeadId = leads[0].Id, // Budi
                SourceType = NoteSourceType.Note,
                Content = "Follow up: Pak Budi menanyakan promo DP ringan untuk Avanza. Informasi: DP mulai 20jt, cicilan 5.5jt x 60 bulan. Belum konfirmasi test drive.",
                Language = NoteLanguage.Id
            },
            new()
            {
                LeadId = leads[1].Id, // John
                SourceType = NoteSourceType.WhatsAppMessage,
                Content = "Hi John, thank you for your interest in Honda Civic RS. The car is available for test drive this week. I've sent the brochure to your email. Let me know if you'd like to schedule a visit.",
                Language = NoteLanguage.En
            },
            new()
            {
                LeadId = leads[1].Id, // John
                SourceType = NoteSourceType.CallLog,
                Content = "Called John on Monday. He's very interested but wants to compare with Toyota Corolla Altis before deciding. Mentioned budget around 500-550 million. Promised to visit the showroom this weekend with his wife.",
                Language = NoteLanguage.En
            },
            new()
            {
                LeadId = leads[2].Id, // Siti
                SourceType = NoteSourceType.WhatsAppMessage,
                Content = "Selamat siang Bu Siti, terima kasih sudah melakukan test drive Mitsubishi Pajero Dakar kemarin. Bagaimana kesan Ibu? Untuk harga spesial bulan ini ada diskon Rp 30jt. Kami tunggu kabar selanjutnya ya.",
                Language = NoteLanguage.Id
            },
            new()
            {
                LeadId = leads[2].Id, // Siti
                SourceType = NoteSourceType.Note,
                Content = "Follow up test drive: Ibu Siti puas dengan performa Pajero. Masih negosiasi harga — minta diskon tambahan 5jt. Warna pilihan: hitam. Rencana bayar cash.",
                Language = NoteLanguage.Id
            },
            new()
            {
                LeadId = leads[3].Id, // Michael
                SourceType = NoteSourceType.CallLog,
                Content = "Michael called back. He's very interested in Fortuner VRZ 4x2. Current price offer is 550 million but he wants it down to 530 million. He has a trade-in vehicle (2019 CR-V). Need manager approval for discount. Meeting scheduled for Thursday.",
                Language = NoteLanguage.En
            },
            new()
            {
                LeadId = leads[3].Id, // Michael
                SourceType = NoteSourceType.WhatsAppMessage,
                Content = "Hi Michael, we've reviewed your trade-in offer for the 2019 CR-V. Our appraisal team values it at 250 million. Combined with the Fortuner discount, your monthly payment would be approximately 7.2 million for 60 months. Ready to proceed?",
                Language = NoteLanguage.En
            },
            new()
            {
                LeadId = leads[4].Id, // Dewi
                SourceType = NoteSourceType.Note,
                Content = "Deal closed! Bu Dewi membeli Honda Brio Satya E CVT warna merah. Harga deal Rp 185jt termasuk diskon 5jt. Pembayaran cash. Mobil akan diantar hari Sabtu. Selamat Bu Dewi! 🎉",
                Language = NoteLanguage.Id
            },
        };
        dbContext.LeadNotes.AddRange(notes);
        await dbContext.SaveChangesAsync();

        // ── Generate embeddings for all notes ────────────────────
        // First save all chunks without embeddings (so text is searchable even if HF fails)
        // Then attempt to embed them — if embedding fails, chunks still exist for fallback
        logger.LogInformation("Creating chunks for {Count} notes...", notes.Count);

        var allChunks = new List<LeadDocumentChunk>();
        foreach (var note in notes)
        {
            var lead = leads.First(l => l.Id == note.LeadId);
            var chunks = chunkingService.Chunk(note, lead);
            allChunks.AddRange(chunks);
            dbContext.LeadDocumentChunks.AddRange(chunks);
        }
        await dbContext.SaveChangesAsync();
        logger.LogInformation("Saved {Count} chunks, now generating embeddings...", allChunks.Count);

        // Try to embed each chunk (non-fatal if embedding service is unreachable)
        int embeddedCount = 0;
        foreach (var chunk in allChunks)
        {
            try
            {
                var embedding = await embeddingService.EmbedAsync(chunk.Content);
                chunk.Embedding = embedding;
                chunk.LastEmbeddedAt = DateTime.UtcNow;
                embeddedCount++;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to embed chunk {ChunkId}, will retry on reindex", chunk.Id);
            }
        }

        if (embeddedCount > 0)
        {
            await dbContext.SaveChangesAsync();
            logger.LogInformation("Successfully embedded {Count}/{Total} chunks", embeddedCount, allChunks.Count);
        }
        else
        {
            logger.LogWarning("No chunks were embedded. RAG will fall back to keyword search. Check HuggingFace endpoint configuration.");
        }

        logger.LogInformation("Data seeding completed successfully!");
    }
}