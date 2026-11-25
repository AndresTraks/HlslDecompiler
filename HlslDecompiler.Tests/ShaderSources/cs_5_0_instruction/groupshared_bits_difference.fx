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
	int4 r0;
	int4 r1;
	int4 r2;
	int4 r3;
	r0 = i[sv_groupindex.x];
	g0[sv_groupindex.x].m0 = asfloat(r0);
	r0.x = asint(f[sv_groupindex.x]);
	r0.x = asint(asfloat(r0.x) * 3);
	r1.xy = sv_groupindex.xx + int2(64, 128);
	r2 = i[r1.x];
	r1 = i[r1.y];
	r0.yzw = r2.xyz;
	g0[sv_groupindex.x].m4 = asfloat(r0);
	g0[sv_groupindex.x].m8 = asfloat(r2.w);
	GroupMemoryBarrierWithGroupSync();
	r0.x = sv_groupindex.x & 48;
	r2 = asint(g0[r0.x].m0);
	r3 = asint(float4(g0[r0.x].m4.y, g0[r0.x].m4.z, g0[r0.x].m4.w, g0[r0.x].m8));
	r0.x = asint(g0[r0.x].m4.x);
	r0.z = asint(asfloat(r0.x) + 1);
	r2 = r2 + -(r3);
	r1 = r1 + -(r3);
	r1.xyw = r2.xyw * r1.xyw;
	r1.x = r1.y + r1.x;
	r0.y = r1.w;
	r0.x = r1.z * r2.z + r1.x;
	r1.x = (sv_groupindex.x & ~15) | (1 & 15);
	r1.x = asint(g0[r1.x].m0.y);
	r0.w = r1.x + 7;
	o[sv_groupindex.x] = r0;
}
