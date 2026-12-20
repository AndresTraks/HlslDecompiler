float4 color;
float4 light;
sampler2D diffuse;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	half4 t0 = tex2D(diffuse, texcoord.zw);
	half4 t1 = t0 * color;
	return float4(t1.xyz * light.xyz + t0.xyz, t1.w);
}
