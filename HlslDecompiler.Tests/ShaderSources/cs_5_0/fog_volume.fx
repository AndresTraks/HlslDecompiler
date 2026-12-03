cbuffer Params : register(b0)
{
	float3 cameraPos;
	float stepSize;
	float3 fogColour;
	float density;
	uint3 gridSize;
};

SamplerState linearSampler;
Texture3D<float> noise;
RWTexture3D<float4> fogVolume : register(u0);

[numthreads(4, 4, 4)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	if (any(sv_dispatchthreadid >= gridSize)) return;
	float3 t0 = normalize(2 * (((float3)sv_dispatchthreadid + 0.5) / (float3)gridSize) - 1);
	float4 t1 = float4(0, 0, 0, 1);
	for (uint t2 = 0; t2 < 16; t2 = t2 + 1) {
		float t3 = noise.SampleLevel(linearSampler, 0.100000001 * (t0 * ((float)t2 * stepSize) + cameraPos), 0).x;
		float t4 = saturate(t3) * density;
		float3 t5 = t1.w * (t4 * fogColour);
		float4 t6 = float4(t5 * stepSize + t1.xyz, t1.w * exp(-t4 * stepSize));
		if (t6.w < 0.00999999978) {
			t1 = t6;
			break;
		}
		t1 = t6;
	}
	fogVolume[sv_dispatchthreadid] = t1;
}
