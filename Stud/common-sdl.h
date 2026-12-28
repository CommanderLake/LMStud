#pragma once
#include <SDL2\SDL.h>
#include <SDL2\SDL_audio.h>
#include <condition_variable>
#include <cstdint>
#include <vector>
#include <mutex>
//
// SDL Audio capture
//
class audio_async{
public:
	audio_async(int len_ms);
	~audio_async();
	bool init(int capture_id, int sample_rate);
	// start capturing audio via the provided SDL callback
	// keep last len_ms milliseconds of audio in a circular buffer
	bool resume();
	bool pause();
	// callback to be called by SDL
	void callback(uint8_t* stream, int len);
	// Wait for the next block, preserving any later samples for the next read.
	bool read(size_t samples, std::vector<float>& audio, bool& caughtUp);
private:
	SDL_AudioDeviceID m_dev_id_in = 0;
	int m_len_ms = 0;
	bool m_running = false;
	std::condition_variable m_ready;
	std::mutex m_mutex;
	std::vector<float> m_audio;
	size_t m_audio_pos = 0;
	size_t m_audio_len = 0;
};
// Return false if need to quit
bool sdl_poll_events();