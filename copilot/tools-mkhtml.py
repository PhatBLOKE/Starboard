import sys, markdown, re
src, dst = sys.argv[1], sys.argv[2]
md = open(src, encoding='utf-8').read()
body = markdown.markdown(md, extensions=['tables', 'fenced_code', 'toc'])
css = """
body{background:#0b1118;color:#d6e6f2;font:16px/1.6 'Segoe UI',system-ui,sans-serif;max-width:980px;margin:0 auto;padding:28px 32px 60px}
h1{color:#6edcff;font-size:2.1em;letter-spacing:.04em;border-bottom:2px solid #1f3a4d;padding-bottom:.3em}
h2{color:#6edcff;margin-top:1.8em;border-bottom:1px solid #1f3a4d;padding-bottom:.2em}
h3{color:#9fe6ff}
a{color:#ffc65c} code{background:#13202c;color:#9fe6ff;padding:1px 5px;border-radius:4px;font-family:Consolas,monospace;font-size:.92em}
pre{background:#13202c;padding:12px 14px;border-radius:8px;overflow:auto} pre code{padding:0}
table{border-collapse:collapse;width:100%;margin:12px 0;font-size:.95em} th,td{border:1px solid #1f3a4d;padding:7px 10px;vertical-align:top;text-align:left}
th{background:#13202c;color:#9fe6ff} tr:nth-child(even) td{background:#0f1821}
blockquote{border-left:4px solid #ffc65c;margin:0;padding:4px 16px;color:#b8c7d3;background:#111a23}
hr{border:0;border-top:1px solid #1f3a4d;margin:28px 0}
"""
html = f"<!DOCTYPE html><html lang='en-GB'><head><meta charset='utf-8'><title>SC Voice Copilot: read me</title><style>{css}</style></head><body>{body}</body></html>"
open(dst, 'w', encoding='utf-8').write(html)
