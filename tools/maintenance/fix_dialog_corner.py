from pathlib import Path
R=Path(__file__).resolve().parents[2]
p=R/'src/Helper/Theme/ParchmentResize.cs';s=p.read_text(encoding='utf-8');s=s.replace('int edge=CloseBox.Contains(point)?0:EdgeAt(point,ClientSize);','int edge=CloseBox.Contains(point)&&point.X<ClientSize.Width-12?0:EdgeAt(point,ClientSize);');p.write_text(s,encoding='utf-8')
p=R/'tests/source/InputRepairTests.cs';s=p.read_text(encoding='utf-8');s=s.replace('edge==2||edge==5||edge==8?before.Right-16','edge==5?before.Right-10:edge==2||edge==8?before.Right-16');p.write_text(s,encoding='utf-8')
print('Top-right outer edge resizes; close button center remains a close action.')
