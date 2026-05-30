namespace Draftly.Infrastructure.Services;

using Draftly.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using OpenAI.Chat;

public class OpenAIService : IAIService
{
    private readonly ChatClient _client;

    public OpenAIService(IConfiguration config)
    {
        var apiKey = config["OpenAI:ApiKey"]!;
        _client = new ChatClient("gpt-4o", apiKey);
    }

    public async Task<string> GenerateDraftReplyAsync(
        string originalEmailBody,
        string senderName,
        string subject,
        string? styleProfile,
        string tone = "professional")
    {
        var styleSection = styleProfile != null
            ? $"\n\nUser's writing style profile (learned from past emails):\n{styleProfile}"
            : "";

        var prompt = $"""
            You are an AI email assistant. Generate a reply to the following email.
            
            Tone: {tone}
            Subject: {subject}
            From: {senderName}
            {styleSection}
            
            Original Email:
            {originalEmailBody}
            
            Write ONLY the reply body. No subject line. No "Dear AI" meta-commentary.
            Match the user's style if a style profile is provided.
            Keep it concise, natural, and professional.
            """;

        var response = await _client.CompleteChatAsync(prompt);
        return response.Value.Content[0].Text;
    }

    public async Task<string> BuildStyleProfileAsync(IEnumerable<string> sentEmails)
    {
        var emailSamples = string.Join("\n---\n", sentEmails.Take(10));

        var prompt = $"""
            Analyze these email samples written by a user and create a concise style profile.
            
            Emails:
            {emailSamples}
            
            Return a JSON object with these fields:
            - tone: (formal/semi-formal/casual)
            - greeting_style: typical greeting used
            - closing_style: typical sign-off used
            - avg_length: (short/medium/long)
            - key_phrases: array of characteristic phrases
            - signature: detected signature if any
            
            Return ONLY valid JSON, nothing else.
            """;

        var response = await _client.CompleteChatAsync(prompt);
        return response.Value.Content[0].Text;
    }
}