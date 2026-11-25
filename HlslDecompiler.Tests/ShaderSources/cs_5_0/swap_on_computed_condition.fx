StructuredBuffer<uint4> i : register(t0);
RWStructuredBuffer<uint4> o : register(u0);

struct G0Element
{
	float4 m0;
	float4 m4;
};

groupshared G0Element g0[64];

[numthreads(64, 1, 1)]
void main(uint sv_groupindex : SV_GroupIndex)
{
	int4 t0 = i[sv_groupindex];
	uint t1 = i[sv_groupindex + 128].x & 7;
	uint4 t2 = i[sv_groupindex + 64];
	if (t1 < 6) {
		t0 = t0 & -4;
		t2 = t2 | 3;
		int3 t3 = t2.xyz - t0.xyz;
		if (t1 < 3) {
			int t6 = t0.w;
			int t7 = t0.z;
			int t8 = t0.y;
			int t9 = t0.x;
			int t4 = dot(t3.yxz, i[sv_groupindex + 192].yxz - t0.yxz);
			bool t5 = (dot(t3, t3) * 32) < (uint)(63.4999886 * (float)t4) && t4 > 0;
			t0 = t5 ? t2 : t0;
			t2 = t5 ? uint4(t9, t8, t7, t6) : t2;
		} else {
			int t12 = t0.z;
			int t13 = t0.y;
			int t14 = t0.x;
			int t10 = dot(t3.yxz, i[sv_groupindex + 192].yxz - t0.yxz);
			bool t11 = (dot(t3, t3) * 32) < (uint)(63.4999886 * (float)t10) && t10 > 0;
			t0.xyz = t11 ? t2.xyz : t0.xyz;
			t2.xyz = t11 ? uint3(t14, t13, t12) : t2.xyz;
		}
	}
	g0[sv_groupindex].m0 = asfloat(t0);
	g0[sv_groupindex].m4 = asfloat(t2);
	GroupMemoryBarrierWithGroupSync();
	o[sv_groupindex] = 3 * asint(g0[sv_groupindex ^ 1].m0) ^ asint(g0[sv_groupindex ^ 1].m4);
}
