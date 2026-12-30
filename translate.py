import sys,base64,pathlib
root=pathlib.Path(__file__).resolve().parent
import sentencepiece as sp,ctranslate2 as ct
d=root/'translate-en_zh-1_9'
processor=sp.SentencePieceProcessor(model_file=str(d/'sentencepiece.model'))
engine=ct.Translator(str(d/'model'),device='cpu',compute_type='int8',intra_threads=3)
for line in sys.stdin:
    try:
        texts=[base64.b64decode(x).decode() for x in line.strip().split()]
        results=engine.translate_batch(processor.encode(texts,out_type=str),beam_size=2,max_decoding_length=190,max_batch_size=8)
        print(' '.join(base64.b64encode(''.join(r.hypotheses[0]).replace('▁',' ').strip().encode()).decode() or '-' for r in results),flush=True)
    except Exception:
        print('-',flush=True)
