RWStructuredBuffer<uint> keys : register(u0);

groupshared uint g0[128];

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_groupid : SV_GroupID;
};

[numthreads(128, 1, 1)]
void main(CS_IN i)
{
	uint t0 = 128 * i.sv_groupid.x + i.sv_groupindex;
	g0[i.sv_groupindex] = keys[t0];
	GroupMemoryBarrierWithGroupSync();
	[loop]
	for (uint t1 = 2; t1 <= 128; t1 *= 2) {
		[loop]
		for (uint t2 = t1 >> 1; t2 > 0; t2 >>= 1) {
			uint t3 = t2 ^ i.sv_groupindex;
			uint t4 = g0[i.sv_groupindex];
			uint t5 = g0[t3];
			bool t6 = (t1 & i.sv_groupindex) == 0;
			GroupMemoryBarrierWithGroupSync();
			if (i.sv_groupindex < t3 && t6 == (t5 < t4)) {
				g0[i.sv_groupindex] = t5;
				g0[t3] = t4;
			}
			GroupMemoryBarrierWithGroupSync();
		}
	}
	keys[t0] = g0[i.sv_groupindex];
}
