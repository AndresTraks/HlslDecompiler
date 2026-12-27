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
	float4 t0 = i[sv_groupindex];
	g0[sv_groupindex].m0.x = t0.w;
	g0[sv_groupindex].m0.w = t0.x;
	g0[sv_groupindex].m4.xyz = float3(t0.yz, t0.x + t0.y);
	GroupMemoryBarrierWithGroupSync();
	uint t1 = (sv_groupindex + 1) & 7;
	uint t2 = (sv_groupindex + 2) & 7;
	float t3 = g0[t1].m0.x;
	float2 t4 = float2(g0[t1].m4.x, g0[t1].m4.y);
	o[sv_groupindex] = float4(g0[t1].m0.w, t3 * t4, g0[t1].m4.z);
	o[sv_groupindex + 8] = float4(t3, float3(g0[t1].m4.y, g0[t1].m4.x, g0[t1].m0.w));
	o[sv_groupindex + 16] = g0[t2].m0.w;
}
