Texture2D<uint> ids;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	uint t0 = ids.Load(int3((int2)sv_position.xy, 0)).x;
	uint2 t1 = f32tof16(sv_position.xy);
	return float4(0.03125 * (float)countbits(t0), 0.000000000232830644 * (float)reversebits(t0), f16tof32(t1.x | (t1.y << 16)) + f16tof32(t1.y & 65535), 0.03125 * (float)firstbithigh(t0));
}
