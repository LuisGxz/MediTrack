function s(e,t){let r=e?.error;return r?.errors&&Object.keys(r.errors).length>0?Object.values(r.errors).flat():r?.detail?[r.detail]:[t]}export{s as a};
