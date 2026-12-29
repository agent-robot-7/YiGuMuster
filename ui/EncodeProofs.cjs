// Optional web-encoding step. PNG proofs from Preview.ps1 are kept unchanged.
const fs=require('node:fs')
const path=require('node:path')
const sharp=require(process.env.YIGU_SHARP || 'sharp')
const root=path.resolve(__dirname,'..')
const old=process.argv[2]
const destination=path.join(root,'previews')
fs.mkdirSync(destination,{recursive:true})
async function write(root,prefix){
    const keys=Object.keys(JSON.parse(fs.readFileSync(path.join(root,'preview.json'),'utf8')))
    if(!prefix)keys.push('dossier-focus')
    const queue=keys.slice()
    async function worker(){
        while(queue.length){
            const key=queue.pop()
            const input=path.join(root,key+'.png')
            const target=path.join(destination,prefix+key+'.webp')
            if(fs.existsSync(target)&&fs.statSync(target).mtimeMs>=fs.statSync(input).mtimeMs)continue
            const image=sharp(input)
            const source=await image.metadata()
            const out=await image.webp(prefix?{lossless:true,effort:3}:{quality:94,effort:3,smartSubsample:true}).toFile(target)
            if(source.width!==out.width||source.height!==out.height)throw Error('Dimension mismatch for '+key)
        }
    }
    await Promise.all([worker(),worker(),worker()])
    console.log(keys.length+' screens retained at native resolution: '+root)
}
async function run(){
    await write(root,'')
    if(old)await write(old,'old-')
}
run().catch(e=>{console.error(e);process.exitCode=1})
