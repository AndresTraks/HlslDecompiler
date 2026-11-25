RWStructuredBuffer<uint> o : register(u0);

[numthreads(64, 1, 1)]
void main(uint sv_groupindex : SV_GroupIndex)
{
	int2 r0;
	int r1;
	r0.x = (uint)sv_groupindex.x / 3;
	r1 = (uint)sv_groupindex.x % 3;
	r0.y = r1.x * 3;
	r0.x = r0.x * 16 + r0.y;
	o[sv_groupindex.x] = r0.x;
}
