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
	float4 t0 = g0[(i.sv_groupthreadid.y + 1) & 7][(i.sv_groupthreadid.x + 1) & 7];
	float2 t1 = g0[i.sv_groupthreadid.y][(i.sv_groupthreadid.x + 7) & 7].zw;
	dst[i.sv_dispatchthreadid.xy] = t0 * k + float4(t1, t0.x * t1);
}
