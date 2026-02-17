import { useState, useRef } from 'react';
import api from '../services/api.js';

export default function ImageUpload() {
  const [files, setFiles] = useState([]);
  const [uploading, setUploading] = useState(false);
  const [result, setResult] = useState(null);
  const [error, setError] = useState(null);
  const ref = useRef();

  const handleUpload = async () => {
    if (!files.length) return; setUploading(true); setError(null); setResult(null);
    try { setResult(await api.uploadImages(files)); setFiles([]); if(ref.current)ref.current.value=''; }
    catch(e){ setError(e.message); } finally { setUploading(false); }
  };

  return (<div>
    <h1 className="text-2xl font-bold text-gray-900 mb-2">Upload Images</h1>
    <p className="text-gray-500 mb-8">Batch upload AI-generated images. Filenames must contain the 10-digit NPI.</p>
    <div className="bg-white border border-gray-200 rounded-xl p-8 max-w-2xl">
      <div className="border-2 border-dashed border-gray-300 rounded-xl p-10 text-center cursor-pointer hover:border-brand-400" onClick={()=>ref.current?.click()}>
        <div className="text-4xl mb-3">🖼️</div>
        {files.length>0?<><p className="font-medium text-gray-700">{files.length} files selected</p><p className="text-sm text-gray-400 mt-1">{files.slice(0,5).map(f=>f.name).join(', ')}{files.length>5&&` ...+${files.length-5}`}</p></>
        :<><p className="font-medium text-gray-700">Click to select images</p><p className="text-sm text-gray-400 mt-1">PNG, JPG, or WebP — up to 100 files</p></>}
        <input ref={ref} type="file" accept=".png,.jpg,.jpeg,.webp" multiple onChange={e=>{setFiles(Array.from(e.target.files));setResult(null);}} className="hidden"/>
      </div>
      <button onClick={handleUpload} disabled={!files.length||uploading} className="mt-6 w-full bg-brand-600 text-white py-3 rounded-lg font-medium hover:bg-brand-700 disabled:opacity-50">{uploading?`Uploading...`:`Upload ${files.length||''} Images`}</button>
      {error&&<div className="mt-4 bg-red-50 text-red-700 px-4 py-3 rounded-lg text-sm">{error}</div>}
      {result&&<div className="mt-6 space-y-3"><div className="bg-green-50 text-green-700 px-4 py-3 rounded-lg text-sm font-medium">✅ {result.message}</div><div className="bg-gray-50 rounded-lg p-4 text-sm space-y-1"><p><span className="font-medium">Matched:</span> {result.matched}</p><p><span className="font-medium">Unmatched:</span> {result.unmatched}</p></div>
        {result.errors?.length>0&&<details className="text-sm"><summary className="cursor-pointer text-yellow-600 font-medium">Errors ({result.errors.length})</summary><ul className="mt-2 space-y-1 text-gray-600">{result.errors.map((e,i)=><li key={i}>{e.file}: {e.error}</li>)}</ul></details>}
      </div>}
    </div>
    <div className="mt-8 bg-blue-50 rounded-xl p-5 max-w-2xl text-sm text-blue-800">
      <p className="font-semibold mb-2">File Naming</p><p>Each filename must contain the provider's 10-digit NPI: <code className="bg-blue-100 px-1 rounded">1234567890.png</code></p>
    </div>
  </div>);
}
