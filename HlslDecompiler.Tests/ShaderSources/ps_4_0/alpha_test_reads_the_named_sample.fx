float4 cutoff;

SamplerState s;
Texture2D tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = tex.Sample(s, texcoord);
	float t1 = t0.w - cutoff.x;
	clip(t1);
	return t0 * cutoff.y;
}
