StructuredBuffer<uint4> i : register(t0);
StructuredBuffer<float> f : register(t1);
RWStructuredBuffer<uint4> o : register(u0);

struct G0Element
{
	float4 m0;
	float4 m4;
	float m8;
};

groupshared G0Element g0[64];

[numthreads(64, 1, 1)]
void main(uint sv_groupindex : SV_GroupIndex)
{
	g0[sv_groupindex].m0 = asfloat(i[sv_groupindex]);
	uint4 t0 = i[sv_groupindex + 128];
	g0[sv_groupindex].m4 = float4(3 * f[sv_groupindex], asfloat(i[sv_groupindex + 64].xyz));
	g0[sv_groupindex].m8 = asfloat(i[sv_groupindex + 64].w);
	GroupMemoryBarrierWithGroupSync();
	uint t1 = sv_groupindex & 48;
	int4 t2 = asint(float4(g0[t1].m4.y, g0[t1].m4.z, g0[t1].m4.w, g0[t1].m8));
	int t3 = asint(g0[(sv_groupindex & ~15) | (1 & 15)].m0.y);
	int4 t4 = asint(g0[t1].m0) - t2;
	o[sv_groupindex] = uint4((t0.z - t2.z) * t4.z + dot(t4.yx, t0.yx - t2.yx), t4.w * (t0.w - t2.w), asuint(g0[t1].m4.x + 1), t3 + 7);
}
