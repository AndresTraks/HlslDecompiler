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
	float3 t1 = 0;
	float t2 = 1;
	[loop]
	for (uint t3 = 0; t3 < 16; t3++) {
		float t4 = noise.SampleLevel(linearSampler, 0.100000001 * ((float)t3 * stepSize * t0 + cameraPos), 0);
		float t5 = saturate(t4) * density;
		t1 += t5 * fogColour * t2 * stepSize;
		t2 *= exp(-t5 * stepSize);
		if (t2 < 0.00999999978) {
			break;
		}
	}
	fogVolume[sv_dispatchthreadid] = float4(t1, t2);
}
