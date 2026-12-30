cbuffer Params : register(b0)
{
	float4x4 invView;
	uint lightCount;
	float2 invScreen;
};

struct Light
{
	float3 position;
	float radius;
	float3 colour;
	float intensity;
};

StructuredBuffer<Light> lights : register(t0);
Texture2D gbuffer : register(t1);
Texture2D<float> depth;
RWTexture2D<float4> output : register(u0);

groupshared uint g0[32];
groupshared uint g1;

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(8, 8, 1)]
void main(CS_IN i)
{
	if (i.sv_groupindex == 0) {
		g1 = 0;
	}
	GroupMemoryBarrierWithGroupSync();
	float3 t0 = float3(2 * ((float2)i.sv_dispatchthreadid.xy + 0.5) * invScreen - 1, depth.Load(int3(i.sv_dispatchthreadid.xy, 0)));
	for (uint j = i.sv_groupindex; j < lightCount; j += 64) {
		if (distance(lights[j].position, t0) < lights[j].radius) {
			uint t2;
			InterlockedAdd(g1, 1, t2);
			if (t2 < 32) {
				g0[t2] = j;
			}
		}
	}
	GroupMemoryBarrierWithGroupSync();
	float3 t3 = gbuffer.Load(int3(i.sv_dispatchthreadid.xy, 0)).xyz;
	float3 t4 = 0;
	uint t5 = min(g1, 32);
	for (uint k = 0; k < t5; k++) {
		uint t7 = g0[k];
		float t8 = saturate(1 - distance(lights[t7].position, t0) / lights[t7].radius);
		float t9 = t8 * t8;
		t4 += lights[t7].colour * lights[t7].intensity * t9;
	}
	output[i.sv_dispatchthreadid.xy] = float4(t3 * t4, gbuffer.Load(int3(i.sv_dispatchthreadid.xy, 0)).w);
}
