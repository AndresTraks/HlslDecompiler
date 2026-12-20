StructuredBuffer<uint4> i : register(t0);
StructuredBuffer<float> f : register(t1);
RWStructuredBuffer<uint4> o : register(u0);

struct G0Element
{
	uint4 m0;
	uint4 m4;
	uint m8;
};

groupshared G0Element g0[64];

[numthreads(64, 1, 1)]
void main(uint sv_groupindex : SV_GroupIndex)
{
	uint4 t0 = i[sv_groupindex] & 255;
	g0[sv_groupindex].m0 = t0;
	uint4 t1 = i[sv_groupindex + 64] & 255;
	g0[sv_groupindex].m4.yzw = t1.xyz;
	g0[sv_groupindex].m8 = t1.w;
	float t2 = 3 * f[sv_groupindex];
	g0[sv_groupindex].m4.x = asuint(t2);
	GroupMemoryBarrierWithGroupSync();
	if (sv_groupindex < 32) {
		bool t3 = asfloat(g0[sv_groupindex + 32].m4.x) < t2;
		uint4 t4 = uint4(g0[sv_groupindex + 32].m4.y, g0[sv_groupindex + 32].m4.z, g0[sv_groupindex + 32].m4.w, g0[sv_groupindex + 32].m8);
		uint4 t5 = g0[sv_groupindex + 32].m0;
		g0[sv_groupindex].m0 = t3 ? max(t1, t4) : min(t0, t5);
		g0[sv_groupindex].m4.yzw = t3 ? min(t0.xyz, t5.xyz) : max(t1.xyz, t4.xyz);
		g0[sv_groupindex].m8 = t3 ? min(t0.w, t5.w) : max(t1.w, t4.w);
	}
	GroupMemoryBarrierWithGroupSync();
	int t6 = g0[sv_groupindex ^ 1].m4.x;
	float t7 = 0.5 * asfloat(t6) + 1;
	uint4 t8 = uint4(g0[sv_groupindex & 31].m4.y, g0[sv_groupindex & 31].m4.z, g0[sv_groupindex & 31].m4.w, g0[sv_groupindex & 31].m8);
	o[sv_groupindex] = asuint(t7) ^ (3 * t8 ^ g0[sv_groupindex & 31].m0);
}
