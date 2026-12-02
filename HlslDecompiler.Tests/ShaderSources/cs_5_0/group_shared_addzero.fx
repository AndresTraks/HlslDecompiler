StructuredBuffer<float4> input : register(t0);
RWStructuredBuffer<float4> output : register(u0);

groupshared int4 g0;
groupshared int2 g1;

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(32, 1, 1)]
void main(CS_IN i)
{
	if (i.sv_groupindex == 0) {
		g0.x = asuint(input[0].x);
		g0.y = asuint(input[0].y);
		g0.z = asuint(input[1].x);
		g0.w = 1065353216;
		g1.x = 3;
		g1.y = 0;
	}
	GroupMemoryBarrierWithGroupSync();
	int4 t0 = int4(g0.x, g0.y, g0.z, g0.w);
	output[i.sv_dispatchthreadid.x] = float4(asfloat(t0.x) + asfloat(g1.x), asfloat(t0.y) + asfloat(g1.y), asfloat(t0.zw));
	output[i.sv_dispatchthreadid.x + 32] = asfloat(t0);
}
