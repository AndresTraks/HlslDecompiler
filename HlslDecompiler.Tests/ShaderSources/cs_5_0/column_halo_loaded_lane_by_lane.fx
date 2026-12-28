cbuffer cb : register(b0)
{
	float4 w[5];
};

Texture2D src;
RWTexture2D<float4> dst : register(u0);

groupshared float4 g0[68];

struct CS_IN
{
	uint3 sv_groupthreadid : SV_GroupThreadID;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(1, 64, 1)]
void main(CS_IN i)
{
	g0[i.sv_groupthreadid.y] = src.Load(int3(i.sv_dispatchthreadid.x, i.sv_dispatchthreadid.y - 2, 0));
	if (i.sv_groupthreadid.y < 4) {
		g0[i.sv_groupthreadid.y + 64] = src.Load(int3(i.sv_dispatchthreadid.x, i.sv_dispatchthreadid.y + 62, 0));
	}
	GroupMemoryBarrierWithGroupSync();
	float4 t0 = 0;
	[unroll]
	for (int j = 0; j < 5; j++) {
		t0 += g0[i.sv_groupthreadid.y + j] * w[j].x;
	}
	dst[i.sv_dispatchthreadid.xy] = t0;
}
