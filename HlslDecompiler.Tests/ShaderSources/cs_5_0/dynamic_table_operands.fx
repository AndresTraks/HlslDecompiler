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
	uint t0 = i[sv_groupindex] & 7;
	uint t1 = sv_groupindex + 8;
	uint t2 = i[t1];
	o[sv_groupindex] = t2 * icb[t0].x;
	if (icb[(t0 + 1) & 7].x != 0) {
		o[t1] = t2 * icb[t0].x + 5;
	}
}
