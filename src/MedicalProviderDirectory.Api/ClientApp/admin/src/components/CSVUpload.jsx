import { useState, useRef } from 'react';
import api from '../services/api.js';

export default function CSVUpload() {
  const [file, setFile] = useState(null);
  const [uploading, setUploading] = useState(false);
  const [result, setResult] = useState(null);
  const [error, setError] = useState(null);
  const ref = useRef();

  const handleUpload = async () => {
    if (!file) return; setUploading(true); setError(null); setResult(null);
    try { setResult(await api.uploadCSV(file)); setFile(null); if(ref.current) ref.current.value=''; }
    catch(e){ setError(e.message); } finally { setUploading(false); }
  };

  return (<div>
    <h1 className="text-2xl font-bold text-gray-900 mb-2">Upload NPPES CSV</h1>
    <p className="text-gray-500 mb-8">Import provider data from CMS National Provider data files.</p>
    <div className="bg-white border border-gray-200 rounded-xl p-8 max-w-2xl">
      <div className="border-2 border-dashed border-gray-300 rounded-xl p-10 text-center cursor-pointer hover:border-brand-400" onClick={()=>ref.current?.click()}>
        <div className="text-4xl mb-3">📄</div>
        <p className="font-medium text-gray-700">{file?file.name:'Click to select a CSV file'}</p>
        <p className="text-sm text-gray-400 mt-1">{file?`${(file.size/1024).toFixed(1)} KB`:'NPPES format, up to 50MB'}</p>
        <input ref={ref} type="file" accept=".csv" onChange={e=>setFile(e.target.files[0])} className="hidden"/>
      </div>
      <button onClick={handleUpload} disabled={!file||uploading} className="mt-6 w-full bg-brand-600 text-white py-3 rounded-lg font-medium hover:bg-brand-700 disabled:opacity-50">{uploading?'Processing...':'Upload & Parse CSV'}</button>
      {error && <div className="mt-4 bg-red-50 text-red-700 px-4 py-3 rounded-lg text-sm">{error}</div>}
      {result && (<div className="mt-6 space-y-3">
        <div className="bg-green-50 text-green-700 px-4 py-3 rounded-lg text-sm font-medium">✅ {result.message}</div>
        <div className="bg-gray-50 rounded-lg p-4 text-sm space-y-1">
          <p><span className="font-medium">Total rows:</span> {result.summary.totalRows}</p>
          <p><span className="font-medium">Parsed:</span> {result.summary.parsed}</p>
          <p><span className="font-medium">Inserted:</span> {result.summary.inserted}</p>
          <p><span className="font-medium">Updated:</span> {result.summary.updated}</p>
        </div>
      </div>)}
    </div>
  </div>);
}
