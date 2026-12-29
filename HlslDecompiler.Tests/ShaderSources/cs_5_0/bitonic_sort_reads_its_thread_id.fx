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
	for (uint j = 2; j <= 128; j *= 2) {
		[loop]
		for (uint k = j >> 1; k > 0; k >>= 1) {
			uint t3 = k ^ i.sv_groupindex;
			uint t4 = g0[i.sv_groupindex];
			uint t5 = g0[t3];
			bool t6 = (j & i.sv_groupindex) == 0;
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
