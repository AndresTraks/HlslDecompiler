StructuredBuffer<float4> i : register(t0);
RWStructuredBuffer<float4> o : register(u0);

struct G0Element
{
	float4 m0;
	float4 m4;
	float4 m8;
	float4 m12;
	float2 m16;
};

groupshared G0Element g0[8];

[numthreads(8, 1, 1)]
void main(uint sv_groupindex : SV_GroupIndex)
{
	int4 r0;
	float4 r1;
	float4 r2;
	r0 = asint(i[sv_groupindex.x]);
	g0[sv_groupindex.x].m0.x = asfloat(r0.w);
	r0.w = asint(asfloat(r0.y) + asfloat(r0.x));
	g0[sv_groupindex.x].m0.w = (asfloat(r0)).x;
	g0[sv_groupindex.x].m4.xyz = (asfloat(r0)).yzw;
	GroupMemoryBarrierWithGroupSync();
	r0.xy = sv_groupindex.xx + int2(1, 2);
	r0.xy = r0.xy & int2(7, 7);
	r1 = float4(g0[r0.x].m0.w, g0[r0.x].m4.x, g0[r0.x].m4.y, g0[r0.x].m4.z);
	r2.x = g0[r0.x].m0.x;
	r1.yz = r1.yz * r2.xx;
	o[sv_groupindex.x] = r1;
	r2.yzw = float3(g0[r0.x].m0.w, g0[r0.x].m4.x, g0[r0.x].m4.y);
	r0.x = asint(g0[r0.y].m0.w);
	r0.yz = sv_groupindex.xx + int2(8, 16);
	o[r0.y] = r2.xwzy;
	o[r0.z] = asfloat(r0.x);
}
