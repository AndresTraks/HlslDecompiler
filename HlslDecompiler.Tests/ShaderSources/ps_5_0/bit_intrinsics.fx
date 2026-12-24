uint mask;
int sv;

float4 main(nointerpolation uint4 a : A) : SV_Target
{
	return (float)firstbithigh(sv) + (float4)uint4(countbits(a.x & mask), (uint)reversebits(a.y) >> 28, firstbithigh(a.z), firstbitlow(a.w | 0x100));
}
