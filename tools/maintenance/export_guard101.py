from pathlib import Path
R=Path(__file__).resolve().parents[2]
f=R/'tools/export_source.py';s=f.read_text(encoding='utf-8');old="                    arg=ast.get_source_segment(text,call.args[0]);indent=' '*node.col_offset";new="""                    # Inline conditional copies are already guarded; moving the expression
                    # alone would leave its containing 'if' header behind.
                    if lines[node.lineno-1][:node.col_offset].strip():continue
                    arg=ast.get_source_segment(text,call.args[0]);indent=' '*node.col_offset""";assert old in s;s=s.replace(old,new)
needle="        files[name]=text.encode('utf-8');ast.parse(text)"
s=s.replace(needle,"        text=text.replace(\"(p.ROOT/'data/desktop.json').read_bytes()\",\"((p.ROOT/'data/desktop.json').read_bytes() if (p.ROOT/'data/desktop.json').exists() else None)\")\n"+needle)
f.write_text(s,encoding='utf-8')
print('Clean exporter preserves existing inline font guards and optional fresh-checkout state reads.')
