Texture2D src;
RWTexture2D<float4> dst : register(u0);

groupshared float4 g0[10][10];

struct CS_IN
{
	uint3 sv_groupthreadid : SV_GroupThreadID;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

static const float weights[9] =
{
	0.0625, 0.125, 0.0625, 0.125, 0.25, 0.125, 0.0625, 0.125, 0.0625
};

[numthreads(8, 8, 1)]
void main(CS_IN i)
{
	uint2 t0 = i.sv_groupthreadid.y + uint2(1, 2);
	g0[t0.x][i.sv_groupthreadid.x + 1] = src.Load(int3(i.sv_dispatchthreadid.xy, 0));
	GroupMemoryBarrierWithGroupSync();
	float4 t1 = 0;
	[unroll]
	for (int j = 0; j < 3; j++) {
		[unroll]
		for (int k = 0; k < 3; k++) {
			t1 += weights[3 * j + k] * g0[i.sv_groupthreadid.y + j][i.sv_groupthreadid.x + k];
		}
	}
	dst[i.sv_dispatchthreadid.xy] = t1;
}
