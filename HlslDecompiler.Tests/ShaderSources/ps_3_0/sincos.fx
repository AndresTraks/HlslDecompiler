float4 k;

float4 main(float3 texcoord : TEXCOORD) : COLOR
{
	return float4(sin(texcoord.x * k.x), cos(texcoord.x * k.x), sin(texcoord.y), cos(texcoord.z)) * k;
}
