cbuffer C : register(b0)
{
	float bloomStrength;
};

RWTexture2D<float4> dst : register(u0);

groupshared float4 g0[18][18];

struct CS_IN
{
	uint3 sv_groupthreadid : SV_GroupThreadID;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(16, 16, 1)]
void main(CS_IN i)
{
	g0[i.sv_groupthreadid.y][i.sv_groupthreadid.x] = (float4)i.sv_dispatchthreadid.xyxy;
	GroupMemoryBarrierWithGroupSync();
	float3 t0 = 0;
	[loop]
	for (int j = 0; j < 3; j++) {
		uint t2 = j + i.sv_groupthreadid.y;
		[loop]
		for (int k = 0; k < 3; k++) {
			float3 t4 = g0[t2][k + i.sv_groupthreadid.x].xyz;
			t0 += t4;
		}
	}
	uint2 t5 = i.sv_groupthreadid.xy + 1;
	float4 t6 = g0[t5.y][t5.x];
	dst[i.sv_dispatchthreadid.xy] = float4(lerp(t6.xyz, 0.111111112 * t0, bloomStrength), t6.w);
}
