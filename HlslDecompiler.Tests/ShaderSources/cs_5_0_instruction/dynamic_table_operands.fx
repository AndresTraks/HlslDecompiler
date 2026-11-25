static const int4 icb[8] =
{
	int4(3, 0, 0, 0),
	int4(0, 0, 0, 0),
	int4(7, 0, 0, 0),
	int4(0, 0, 0, 0),
	int4(1, 0, 0, 0),
	int4(9, 0, 0, 0),
	int4(0, 0, 0, 0),
	int4(4, 0, 0, 0),
};

StructuredBuffer<uint> i : register(t0);
RWStructuredBuffer<uint> o : register(u0);

[numthreads(8, 1, 1)]
void main(uint sv_groupindex : SV_GroupIndex)
{
	int4 r0;
	r0.x = i[sv_groupindex.x];
	r0.x = r0.x & 7;
	r0.y = sv_groupindex.x + 8;
	r0.z = i[r0.y];
	r0.w = r0.z * icb[r0.x].x;
	o[sv_groupindex.x] = r0.w;
	r0.w = r0.x + 1;
	r0.w = r0.w & 7;
	if (icb[r0.w].x != 0) {
		r0.x = r0.z * icb[r0.x].x + 5;
		o[r0.y] = r0.x;
	}
}
