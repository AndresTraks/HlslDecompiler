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
	int4 r0;
	float4 r1;
	float4 r2;
	r0.xyz = asint(positions[sv_dispatchthreadid.x]);
	r0.w = instanceIndex;
	r1.xyz = asfloat(r0.xyz) * instances[r0.w].scale;
	r1.w = 1;
	r2.x = dot(r1, transpose(instances[r0.w].world)[0]);
	r2.y = dot(r1, transpose(instances[r0.w].world)[1]);
	r2.z = dot(r1, transpose(instances[r0.w].world)[2]);
	r2.w = dot(r1, transpose(instances[r0.w].world)[3]);
	r0.x = 1 & instances[r0.w].flags;
	r0 = asint((r0.x != 0) ? instances[r0.w].tints[1] : instances[r0.w].tints[0]);
	r0 = asint(r2 * asfloat(r0) + instances[7].tints[0]);
	output[sv_dispatchthreadid.x] = asfloat(r0);
}
