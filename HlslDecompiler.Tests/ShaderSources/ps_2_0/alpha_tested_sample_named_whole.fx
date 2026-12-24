float4 key;
float thresh;
sampler2D t;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = tex2D(t, texcoord);
	clip(t0.w - thresh);
	return float4(t0.xyz, saturate(4 * distance(t0.xyz, key.xyz)));
}
