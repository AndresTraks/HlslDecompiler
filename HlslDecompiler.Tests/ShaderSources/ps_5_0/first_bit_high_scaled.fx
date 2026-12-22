Texture2D<uint> ids;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	int3 t0 = int3((int2)sv_position.xy, 0);
	uint2 t1 = f32tof16(sv_position.xy);
	uint t2 = ids.Load(t0).x;
	return float4(0.03125 * (float)countbits(t2), 0.000000000232830644 * (float)reversebits(t2), f16tof32(65536 * t1.y + t1.x) + f16tof32(t1.y & 65535), 0.03125 * (float)firstbithigh(t2));
}
