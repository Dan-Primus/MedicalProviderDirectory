import { useState } from 'react';
import api from '../services/api.js';

export default function PromptGenerator() {
  const [loading, setLoading] = useState(false);
  const [result, setResult] = useState(null);
  const [error, setError] = useState(null);

  const handleGenerate = async () => {
    setLoading(true); setError(null); setResult(null);
    try { setResult(await api.generatePrompts()); }
    catch(e){ setError(e.message); } finally { setLoading(false); }
  };

  const handleRegenerate = async () => {
    setLoading(true); setError(null); setResult(null);
    try { setResult(await api.regeneratePrompts()); }
    catch (e) { setError(e.message); } finally { setLoading(false); }
  };

  return (<div>
    <h1 className="text-2xl font-bold text-gray-900 mb-2">Generate Image Prompts</h1>
    <p className="text-gray-500 mb-8">Create AI image prompts for all providers that don't have one yet.</p>
    <div className="bg-white border border-gray-200 rounded-xl p-8 max-w-2xl">
      <div className="text-center mb-6">
        <div className="text-5xl mb-4">✨</div>
        <h2 className="text-lg font-semibold">Friendly Cartoon Prompt Generator</h2>
        <p className="text-sm text-gray-500 mt-2">Creates prompts based on each provider's specialty, gender, and role.</p>
      </div>

      {/* Ensure buttons are stacked and visible */}
      <div className="flex flex-col gap-3">
        <button
          type="button"
          onClick={handleGenerate}
          disabled={loading}
          className="w-full bg-brand-600 text-white py-3 rounded-lg font-medium hover:bg-brand-700 disabled:opacity-50"
        >
          {loading ? 'Generating...' : 'Generate Prompts for All Providers'}
        </button>

        <button
          type="button"
          onClick={handleRegenerate}
          disabled={loading}
          className="w-full bg-red-600 text-white py-3 rounded-lg font-medium hover:bg-red-700 disabled:opacity-50"
        >
          {loading ? 'Regenerating...' : 'Regenerate Prompts for All Providers'}
        </button>
      </div>

      {error && <div className="mt-4 bg-red-50 text-red-700 px-4 py-3 rounded-lg text-sm">{error}</div>}
      {result && <div className="mt-4 bg-green-50 text-green-700 px-4 py-3 rounded-lg text-sm font-medium">✅ {result.message}</div>}
    </div>
  </div>);
}
