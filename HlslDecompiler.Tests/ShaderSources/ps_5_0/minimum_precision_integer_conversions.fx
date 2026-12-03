min16float scale;
uint bits;
int offset;

float4 main(float4 color : COLOR) : SV_Target
{
	return color * (float)(rsqrt((min16float)countbits(bits) + scale)) + (float)(min16float)offset;
}
