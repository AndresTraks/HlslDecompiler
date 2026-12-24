float4 cutoff;
sampler2D diffuse;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = tex2D(diffuse, texcoord);
	clip(t0.w - cutoff.x);
	return t0 * cutoff.y;
}
