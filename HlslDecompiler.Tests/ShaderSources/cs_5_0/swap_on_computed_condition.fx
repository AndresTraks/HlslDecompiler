StructuredBuffer<uint4> i : register(t0);
RWStructuredBuffer<uint4> o : register(u0);

struct G0Element
{
	uint4 m0;
	uint4 m4;
};

groupshared G0Element g0[64];

[numthreads(64, 1, 1)]
void main(uint sv_groupindex : SV_GroupIndex)
{
	uint4 t0 = i[sv_groupindex];
	uint t1 = i[sv_groupindex + 128].x & 7;
	uint4 t2 = i[sv_groupindex + 64];
	if (t1 < 6) {
		t0 = t0 & -4;
		t2 = t2 | 3;
		int3 t3 = t2.xyz - t0.xyz;
		if (t1 < 3) {
			int t4 = t0.w;
			int t5 = t0.z;
			int t6 = t0.y;
			int t7 = t0.x;
			int t8 = dot(t3, i[sv_groupindex + 192].xyz - t0.xyz);
			bool t9 = (dot(t3, t3) * 32) < (uint)(63.4999886 * (float)t8) && t8 > 0;
			if (t9) {
				t0 = t2;
				t2 = uint4(t7, t6, t5, t4);
			}
		} else {
			int t10 = t0.z;
			int t11 = t0.y;
			int t12 = t0.x;
			int t13 = dot(t3, i[sv_groupindex + 192].xyz - t0.xyz);
			bool t14 = (dot(t3, t3) * 32) < (uint)(63.4999886 * (float)t13) && t13 > 0;
			t0.xyz = t14 ? t2.xyz : t0.xyz;
			t2.xyz = t14 ? uint3(t12, t11, t10) : t2.xyz;
		}
	}
	g0[sv_groupindex].m0 = t0;
	g0[sv_groupindex].m4 = t2;
	GroupMemoryBarrierWithGroupSync();
	o[sv_groupindex] = 3 * g0[sv_groupindex ^ 1].m0 ^ g0[sv_groupindex ^ 1].m4;
}
