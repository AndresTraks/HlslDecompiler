cbuffer Pick : register(b0)
{
	uint layer;
	uint palette;
	uint target;
};

SamplerState samplers[2] : register(s3);
Texture2D cascades[4] : register(t1, space2);
StructuredBuffer<float4> palettes[3] : register(t0, space4);
RWTexture2D<float4> outputs[2] : register(u2, space1);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float4 t0 = cascades[layer].SampleLevel(samplers[layer & 1], 0.001953125 * ((float2)sv_dispatchthreadid.xy + 0.5), 0);
	float4 t1 = palettes[palette][sv_dispatchthreadid.x & 15];
	outputs[target][sv_dispatchthreadid.xy] = t0 * t1 + cascades[sv_dispatchthreadid.z].Load(int3(sv_dispatchthreadid.xy, 0));
}
