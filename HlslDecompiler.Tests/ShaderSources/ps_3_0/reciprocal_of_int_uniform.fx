int count;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	return float4(texcoord * (1.0 / count), 1.0 / count, 1);
}
