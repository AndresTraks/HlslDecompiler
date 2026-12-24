struct Instance
{
	float4x4 world;
	float4 tints[2];
	uint flags;
	float scale;
};

cbuffer Dispatch : register(b0)
{
	uint instanceIndex;
};

ConstantBuffer<Instance> instances[8] : register(b0, space2);

StructuredBuffer<float3> positions : register(t0);
RWStructuredBuffer<float4> output : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float3 t0 = positions[sv_dispatchthreadid.x];
	output[sv_dispatchthreadid.x] = (instances[instanceIndex].flags & 1 ? instances[instanceIndex].tints[1] : instances[instanceIndex].tints[0]) * mul(float4(t0 * instances[instanceIndex].scale, 1), instances[instanceIndex].world) + instances[7].tints[0];
}
