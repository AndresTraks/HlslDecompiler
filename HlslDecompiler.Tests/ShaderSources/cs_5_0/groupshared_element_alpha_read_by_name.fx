cbuffer C : register(b0)
{
	float k;
};

RWTexture2D<float4> dst : register(u0);

groupshared float4 g0[8][8];

struct CS_IN
{
	uint3 sv_groupthreadid : SV_GroupThreadID;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(8, 8, 1)]
void main(CS_IN i)
{
	g0[i.sv_groupthreadid.y][i.sv_groupthreadid.x] = (float4)i.sv_dispatchthreadid.xyxy;
	GroupMemoryBarrierWithGroupSync();
	uint2 t0 = i.sv_groupthreadid.xy + 1;
	float4 t1 = g0[t0.y & 7][t0.x & 7];
	dst[i.sv_dispatchthreadid.xy] = float4(lerp(t1.xyz, t1.xyz * t1.xyz, k), t1.w);
}
