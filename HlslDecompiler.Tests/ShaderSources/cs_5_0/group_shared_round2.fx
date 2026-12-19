StructuredBuffer<float4> input : register(t0);
RWStructuredBuffer<float4> output : register(u0);

groupshared int4 g0;
groupshared int g1[2];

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
		g1[0] = 3;
		g1[1] = 0;
	}
	GroupMemoryBarrierWithGroupSync();
	int4 t0 = g0;
	int t1 = g1[0];
	int t2 = g1[1];
	output[i.sv_dispatchthreadid.x] = asfloat(t0.xyzz) * float4(2, 2, 2, 1) + float4(asfloat(t1), asfloat(t2), asfloat(t0.x) + asfloat(t0.y), 3 * asfloat(t0.w));
}
