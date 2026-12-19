// Test-only loopback transport. No tenant connection or credentials.
const fs=require('fs'),path=require('path'),dir=process.env.IMPRINTS_RENDER_PATH;
const overview=fs.readFileSync(path.join(dir,'overview.json'));
const detail=fs.readFileSync(path.join(dir,'group.json'));
const srv=require('http').createServer((req,res)=>{
    const u=new URL(req.url,'http://localhost');
    res.setHeader('Content-Type','application/json');
    if(u.pathname==='/api/dashboard/overview')return res.end(overview);
    if(u.pathname==='/api/dashboard/drilldown'&&u.searchParams.get('code')==='V3'&&u.searchParams.get('key')==='top')return res.end(detail);
    res.writeHead(404);res.end('{}');
});
srv.listen(0,'127.0.0.1',()=>fs.writeFileSync(path.join(dir,'fixture-'+process.pid+'.txt'),'http://127.0.0.1:'+srv.address().port+'/'));
setTimeout(()=>srv.close(),60000);
