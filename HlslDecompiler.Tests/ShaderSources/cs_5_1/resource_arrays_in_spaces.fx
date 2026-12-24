SamplerState samplers[2] : register(s3, space1);
Texture2D<float> grid[6] : register(t10);
Texture2D cascades[4] : register(t1, space2);
StructuredBuffer<float4> palettes[3] : register(t0, space4);
RWTexture2D<float4> outputs[2] : register(u2, space1);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float2 t0 = 0.001953125 * ((float2)sv_dispatchthreadid.xy + 0.5);
	float4 t1 = cascades[1].SampleLevel(samplers[0], t0, 0);
	float4 t2 = cascades[3].SampleLevel(samplers[1], t0, 1);
	float4 t3 = palettes[2][sv_dispatchthreadid.x & 15];
	outputs[1][sv_dispatchthreadid.xy] = grid[5].Load(int3(sv_dispatchthreadid.xy, 0)).x * (t3 * (t1 + t2));
}
