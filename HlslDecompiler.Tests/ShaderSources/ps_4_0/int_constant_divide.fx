int value;
uint uvalue;

float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	return texcoord * float4((float2)int2(value / 7, value % 13), (float2)uint2(uvalue / 10, uvalue % 6));
}
