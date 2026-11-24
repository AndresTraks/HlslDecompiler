struct Bone
{
	float4x4 m;
	float4 scale;
};

struct Rig
{
	Bone bones[8];
	uint count;
	float3 pad;
};

cbuffer R : register(b0)
{
	Rig rig;
};

RWStructuredBuffer<float4> o : register(u0);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = sv_dispatchthreadid.x % rig.count;
	o[sv_dispatchthreadid.x] = mul(float4(1, 2, 3, 1), rig.bones[t0].m) * rig.bones[t0].scale;
}
